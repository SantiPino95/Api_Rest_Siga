# ApiSiga

API del Sistema Integral de Gestión Agropecuaria (SIGA). Es la fuente de datos común para la web Blazor de administradores e ingenieros y para la futura aplicación móvil de operarios y contratistas.

## Estructura

| Proyecto | Contenido |
| --- | --- |
| `src/ApiSiga.Contracts` | DTOs, enums de roles/módulos/estados, contratos de sincronización y matriz de permisos compartida con los clientes. |
| `src/ApiSiga.Core` | Entidades, abstracciones (`IUsuarioActual`), interfaces de repositorio, interfaces y implementaciones de servicios de aplicación, excepciones y mapeos. |
| `src/ApiSiga.Infrastructure` | `SigaDbContext`, repositorios EF Core, unidad de trabajo, configuraciones, filtro global por empresa, auditoría, semilla demo, hash PBKDF2 y JWT. |
| `src/ApiSiga.Api` | Controladores delgados que solo llaman a los servicios, middleware de errores, autenticación, Swagger, CORS y arranque. |
| `tests/ApiSiga.Tests` | Pruebas de integración con SQLite en memoria. |

## Arquitectura: repositorios, servicios y controladores

La lógica de negocio vive en `src/ApiSiga.Core/Servicios`. Los controladores no conocen
EF Core ni reglas de dominio: solo traducen HTTP a llamadas de servicio.

```
src/ApiSiga.Core/
  Repositorios/                 # contratos de acceso a datos
    IRepositorioEmpresas.cs
    IRepositorioEstablecimientos.cs
    IRepositorioPotreros.cs
    IRepositorioCultivos.cs
    IRepositorioCampanas.cs
    IRepositorioUsuarios.cs
    IRepositorioContratistas.cs
    IRepositorioOperacionesSincronizacion.cs
    IUnidadDeTrabajo.cs
  Servicios/
    IServicioEmpresas.cs        # contratos que consumen los controladores
    ...
    Implementaciones/
      ServicioEmpresas.cs       # autorización, validaciones y reglas
      ...
      ServicioSincronizacion.cs # revalidación de operaciones offline
    Comun/                      # reglas y helpers compartidos

src/ApiSiga.Infrastructure/Persistencia/Repositorios/
  RepositorioEmpresas.cs        # consultas EF Core
  ...
  UnidadDeTrabajo.cs            # SaveChangesAsync + traducción de conflictos
```

Flujo de una petición:

```
Controller → IServicio* → IRepositorio* → SigaDbContext → SQL Server
                    ↘ IUsuarioActual (claims del token)
```

- Los servicios ejecutan la autorización (`ExigirAcceso` / `ExigirGestion`), resuelven la
  empresa desde el token y aplican las validaciones de negocio.
- Los repositorios encapsulan las consultas EF Core y respetan el filtro global
  multi-empresa de `SigaDbContext`.
- `IUnidadDeTrabajo` concentra `SaveChangesAsync` y convierte los conflictos de
  concurrencia y las violaciones de índices únicos en `ErrorDeConflicto` (HTTP 409).
- Los errores esperados se lanzan como `ErrorDeAplicacion` y un middleware los convierte
  en `ProblemDetails` (400/401/403/404/409).
- `ValidacionSesionMiddleware` comprueba el claim `jti` contra la sesión activa en la base;
  un token reemplazado o cerrado deja de servir aunque no haya expirado.
- `AuditoriaInterceptor` completa la auditoría y la `Version` en cada guardado.

## Cliente Blazor

La web (`ObligatorioFrontEnd`) replica la misma separación:

```
Components/Pages → IServicio* → IRepositorio*Http → ClienteApi → API
```

- `Servicios/Repositorios` contiene las implementaciones HTTP y es la única capa que
  conoce rutas y verbos.
- `Servicios/Implementaciones` contiene los servicios que consumen las páginas.
- `Servicios/Api` conserva el transporte común: `ClienteApi`, `ResultadoApi`,
  `ServicioSesion` y la configuración de JSON.
- `Login.razor` depende de `IServicioAutenticacion`, no de una clase concreta.

## Sincronización offline

La API ya expone el punto de entrada para la futura aplicación móvil React Native:

| Método | Ruta | Descripción |
| --- | --- | --- |
| `POST` | `/api/v1/sincronizacion` | Recibe un lote de operaciones acumuladas sin conexión |

Cada operación incluye `ClaveIdempotencia`, entidad, acción, `EntidadId`, `Version` y
`Datos`. El servidor es la autoridad:

- Revalida permisos con el usuario del token; el dispositivo nunca decide privilegios.
- Revalida versiones (`Version`) y reglas de negocio, incluido el solapamiento de
  campañas por potrero.
- Registra cada operación en `OperacionSincronizacion`; reintentar con la misma clave
  devuelve `Duplicada` sin volver a aplicarla.
- Devuelve por operación `Aceptada`, `Duplicada`, `Conflicto` o `Error`, junto con el
  `IdServidor` y la `VersionServidor` para reconciliar la copia local.

## Requisitos

- .NET SDK 10
- SQL Server accesible en `localhost` (Developer/Express o LocalDB)
- `dotnet-ef` 10 (para migraciones)

## Base de datos

`appsettings.json` trae la cadena pensada para ejecutar la API desde Visual Studio
contra el SQL Server local, sin modificarla:

```
Server=localhost;Database=Siga;Trusted_Connection=True;TrustServerCertificate=True;
```

Para usar otra instancia sin tocar el archivo, definí la variable de entorno con doble
guion bajo (el proveedor de configuración la convierte en `ConnectionStrings:SigaDb`):

```powershell
$env:ConnectionStrings__SigaDb = "Server=.\SQLEXPRESS;Database=Siga;Trusted_Connection=True;TrustServerCertificate=True;"
```

Al iniciar, la API aplica las migraciones pendientes (`Database.MigrateAsync`) y después
ejecuta `SemillaDatos.SembrarAsync`. La semilla **solo corre si la tabla `Empresas` está
vacía**: si la base ya tiene datos, no vuelve a sembrar ni pisa cambios. Los ajustes de
datos para bases existentes se aplican con migraciones, sin necesidad de borrar la base.

## Puesta en marcha

```powershell
# API (Swagger en http://localhost:5100/swagger)
dotnet run --project src/ApiSiga.Api --launch-profile http
```

La API es independiente de la web: se puede levantar sola, contra `localhost`, y consumir
desde Swagger o desde cualquier cliente. La web Blazor es un consumidor más.

```powershell
# Pruebas
dotnet test ApiSiga.slnx

# Migraciones
dotnet ef migrations add Nombre --project src/ApiSiga.Infrastructure --startup-project src/ApiSiga.Api --output-dir Persistencia/Migraciones
dotnet ef database update --project src/ApiSiga.Infrastructure --startup-project src/ApiSiga.Api
```

Para reiniciar la demo desde cero:

```powershell
dotnet ef database drop --force --project src/ApiSiga.Infrastructure --startup-project src/ApiSiga.Api
dotnet run --project src/ApiSiga.Api --launch-profile http
```

Al borrar la base, el siguiente arranque la crea, aplica las migraciones y vuelve a
sembrar los usuarios y datos demo.

## Puertos y CORS

| Servicio | HTTP | HTTPS |
| --- | --- | --- |
| API | `http://localhost:5100` | `https://localhost:7100` |
| Web Blazor | `http://localhost:5021` | `https://localhost:7141` |

La web toma la URL base de la API desde `ApiSiga:BaseUrl` en su `appsettings.json`.

La API acepta CORS desde los orígenes configurados en `Cors:Origenes` (por defecto
`http://localhost:5021` y `https://localhost:7141`). Si la web cambia de puerto, hay que
actualizar esa lista. Además de Swagger, la API expone `GET /salud` (anónimo) para
verificar que está arriba.

## Usuarios demo

Contraseña para todos: `siga2026`

| Correo | Rol | Alcance |
| --- | --- | --- |
| `admin@siga.demo` | Administrador general | Todas las empresas |
| `empresa@siga.demo` | Administrador de empresa | Agro del Sur |
| `ingeniero@siga.demo` | Ingeniero agrónomo | Agro del Sur |
| `operario@siga.demo` | Operario de campo | Agro del Sur / La Esperanza |
| `empresa2@siga.demo` | Administrador de empresa | Campo Norte |
| `contratista@siga.demo` | Contratista | Agro del Sur |

## Endpoints

Todos los endpoints salvo el login requieren `Authorization: Bearer <token>`.

| Método | Ruta | Permiso |
| --- | --- | --- |
| `POST` | `/api/v1/auth/login` | Anónimo. Acepta `forzarCierreSesion` para cerrar la sesión activa |
| `GET` | `/api/v1/auth/yo` | Autenticado. Devuelve el perfil de la sesión |
| `POST` | `/api/v1/auth/logout` | Autenticado. Cierra la sesión actual (`204`) |
| `GET/POST` | `/api/v1/empresas` | Ver: administrador general y de empresa. Gestionar: solo general |
| `GET/POST` | `/api/v1/usuarios` | Ver y gestionar: administradores. El de empresa solo dentro de su empresa |
| `GET/POST` | `/api/v1/establecimientos` | Ver: administrador, ingeniero y operario. Gestionar: administradores |
| `GET/POST` | `/api/v1/potreros` | Ver: administrador, ingeniero y operario. Gestionar: administradores |
| `GET/POST` | `/api/v1/cultivos` | Ver: administrador, ingeniero y operario. Gestionar: administradores e ingeniero |
| `GET/POST` | `/api/v1/campanas` | Ver: administrador, ingeniero y operario. Gestionar: administradores e ingeniero |
| `PUT` | `/api/v1/campanas/{id}/potreros/{campanaPotreroId}/cerrar` | Gestionar campañas. Cierra un potrero de la campaña |
| `GET/POST` | `/api/v1/tipos-evento` | Ver catálogos. Gestionar: administradores e ingeniero |
| `GET/POST` | `/api/v1/tipos-tarea` | Ver catálogos. Gestionar: administradores e ingeniero |
| `GET/POST` | `/api/v1/eventos` | Ver: administradores, ingeniero y operario. Registrar: ingeniero y operario |
| `POST` | `/api/v1/eventos/{id}/fotografias` | Multipart. Registrar fotografías del evento |
| `PUT` | `/api/v1/eventos/{id}/fotografias/{fotoId}/ocultar` | Ocultar una fotografía con motivo |
| `GET` | `/api/v1/eventos/{id}/fotografias/{fotoId}/archivo` | Descargar el binario de la fotografía |
| `GET/POST` | `/api/v1/tareas` | Ver: administradores, ingeniero, operario y contratista. Crear: solo ingeniero |
| `PUT` | `/api/v1/tareas/{id}/asignar` | Asignar a un operario o contratista |
| `PUT` | `/api/v1/tareas/{id}/realizar` | Ejecutar con resultado y recursos usados |
| `PUT` | `/api/v1/tareas/{id}/verificar` | Verificar una tarea realizada |
| `PUT` | `/api/v1/tareas/{id}/anular` | Anular antes de la verificación |
| `GET/POST` | `/api/v1/insumos` | Ver: administradores e ingeniero. Gestionar: administradores |
| `GET/POST` | `/api/v1/maquinaria` | Ver: administradores e ingeniero. Gestionar: administradores |
| `GET/POST` | `/api/v1/contratistas` | Ver y gestionar: administradores |
| `GET` | `/api/v1/reportes/actividad` | Agregados de actividad por rango |
| `GET` | `/api/v1/reportes/costos` | Costos de tareas por campaña y tipo |
| `GET` | `/api/v1/reportes/tareas` | Distribución de tareas por estado, tipo y potrero |
| `GET` | `/api/v1/auditoria` | Ver: administradores. El de empresa solo ve su empresa |
| `POST` | `/api/v1/sincronizacion` | Autenticado. Cada operación se revalida con el rol y la empresa del token |

Cada recurso expone además `GET /{id}`, `PUT /{id}` y `DELETE /{id}`.

Los listados de establecimientos, potreros, cultivos, campañas y usuarios aceptan
`?empresaId=` para que el administrador general filtre por empresa. Si el usuario tiene
empresa en el token, el parámetro se ignora y se fuerza la empresa de la sesión.

Al actualizar una campaña, `potreroIds` es opcional: `null` conserva la selección actual
y una lista la reemplaza. Quitar un potrero es una baja lógica (la asignación queda
`Anulada`) para no perder eventos, tareas ni auditoría, y se reutiliza si el potrero se
vuelve a agregar. El cierre por potrero acepta `fechaFin` y `version` opcionales; sin
`fechaFin` usa la fecha UTC actual y es idempotente si el potrero ya está cerrado.

`DELETE` siempre es lógico y responde `204`: empresas, establecimientos, potreros,
cultivos y usuarios quedan con `Activo = false`; las campañas se anulan
(`Estado = Anulada`). No se borran filas, para preservar historial y relaciones.

## Reglas implementadas

- Aislamiento por empresa con filtro global de EF; el administrador general no tiene empresa y ve todo.
- `EmpresaId` se toma del token, nunca del cuerpo (el administrador general puede indicarlo al crear).
- Concurrencia optimista con `Version`: una versión vieja devuelve `409`.
- Una campaña no puede solaparse con otra campaña activa sobre el mismo potrero.
- No se permiten nombres duplicados dentro de la empresa, el establecimiento o la campaña.
- Auditoría automática de altas, ediciones y desactivaciones.
- JWT con claims `jti`, `sub`, `email`, `role`, `empresa_id` y `establecimiento_id` (múltiples).
- Sesión única por usuario: un `jti` se registra en `SesionesUsuario` y `ValidacionSesionMiddleware` lo verifica en cada petición. Un segundo login devuelve `409` con `codigo = sesion_activa`; el cliente puede reintentar con `forzarCierreSesion: true` para cerrar la otra sesión. `logout`, el cambio de contraseña, la desactivación y la edición del usuario cierran la sesión. La política se configura en `SesionUnica:Modo` (`Bloquear` por defecto; `Reemplazar` la usa la suite de pruebas).
- Los usuarios se crean con contraseña inicial definida por el administrador (PBKDF2).
  El administrador general puede asignar cualquier rol y empresa; el de empresa solo
  roles operativos (ingeniero, operario y contratista) dentro de su empresa.
- El correo es único e insensible a mayúsculas. Un operario debe tener al menos un
  establecimiento. La empresa de un usuario nunca se toma del cuerpo cuando quien
  opera es un administrador de empresa.
- El listado de usuarios incluye `EmpresaId` y `EmpresaNombre`, y la desactivación es
  lógica. No se puede desactivar el propio usuario ni dejar el sistema sin ningún
  administrador general activo. El `HashContrasena` se omite en la auditoría.
- Un administrador de empresa tampoco puede editar su propio usuario (ni sus roles ni su
  alcance). La restricción se aplica en la API; la web debe ocultar la acción de edición
  sobre el usuario de la sesión para no ofrecer una operación que devuelve `403`.
- La sincronización offline es idempotente por `ClaveIdempotencia` y vuelve a validar
  permisos, versiones y solapamientos en el servidor. Si dos dispositivos envían la misma
  clave a la vez, el índice único evita duplicados y el segundo recibe `Duplicada`.
- Un evento solo puede registrarse sobre un potrero de campaña activo de la empresa. La
  fecha no puede ser futura, el tipo debe estar activo y el operario solo puede operar en
  sus establecimientos asignados. Un evento anulado no se edita.
- Las fotografías se guardan en disco (multipart) y la base solo conserva la referencia y
  el hash. Se ocultan con baja lógica y nunca se devuelven binarios en los listados.
- Las tareas siguen la máquina `Planificada → Asignada → Realizada → Verificada`, con
  anulación posible antes de la verificación. El costo se calcula en el servidor a partir
  de los insumos y la maquinaria activos de la misma empresa.
- Un contratista solo ve y ejecuta las tareas que tiene asignadas.
- La auditoría se expone paginada con filtros por entidad, actor, fecha y empresa. El
  administrador de empresa solo ve los registros de su empresa.

## Almacenamiento de fotografías

El binario se guarda en la ruta indicada por `Almacenamiento:RutaFotos`. Por defecto se
resuelve en `datos/fotos` dentro del contenido de la API:

```json
"Almacenamiento": {
  "RutaFotos": "datos/fotos"
}
```

La ruta puede ser absoluta. Las pruebas usan un directorio temporal propio para no
contaminar la carpeta de datos.

## Pendiente

La interfaz móvil que consumirá `/api/v1/sincronizacion`. El modelo de datos, los módulos
de A2 y el endpoint de sincronización ya están disponibles.
