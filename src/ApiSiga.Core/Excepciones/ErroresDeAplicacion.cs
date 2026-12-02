namespace ApiSiga.Core.Excepciones;

/// <summary>
/// Error esperado del dominio/aplicación. La API lo traduce a un ProblemDetails
/// con el código HTTP correspondiente, sin que los controladores conozcan las reglas.
/// </summary>
public abstract class ErrorDeAplicacion : Exception
{
    protected ErrorDeAplicacion(string mensaje) : base(mensaje)
    {
    }

    /// <summary>Código HTTP con el que la API responderá (400, 401, 403, 404, 409...).</summary>
    public abstract int CodigoEstado { get; }

    /// <summary>Título corto que acompaña la respuesta de error.</summary>
    public abstract string Titulo { get; }
}

/// <summary>Los datos enviados no son válidos (HTTP 400).</summary>
public sealed class ErrorDeValidacion : ErrorDeAplicacion
{
    public ErrorDeValidacion(string mensaje) : base(mensaje)
    {
    }

    public override int CodigoEstado => 400;
    public override string Titulo => "Solicitud inválida";
}

/// <summary>Falta autenticación o las credenciales no son correctas (HTTP 401).</summary>
public sealed class ErrorDeAutenticacion : ErrorDeAplicacion
{
    public ErrorDeAutenticacion(string mensaje) : base(mensaje)
    {
    }

    public override int CodigoEstado => 401;
    public override string Titulo => "No autenticado";
}

/// <summary>El usuario está autenticado pero su rol no permite la acción (HTTP 403).</summary>
public sealed class ErrorDePermiso : ErrorDeAplicacion
{
    public ErrorDePermiso(string mensaje) : base(mensaje)
    {
    }

    public override int CodigoEstado => 403;
    public override string Titulo => "Sin permiso";
}

/// <summary>El registro solicitado no existe o no pertenece a la empresa (HTTP 404).</summary>
public sealed class ErrorNoEncontrado : ErrorDeAplicacion
{
    public ErrorNoEncontrado(string mensaje) : base(mensaje)
    {
    }

    public override int CodigoEstado => 404;
    public override string Titulo => "No encontrado";
}

/// <summary>La operación choca con una regla de negocio o con la versión de otro usuario (HTTP 409).</summary>
public sealed class ErrorDeConflicto : ErrorDeAplicacion
{
    public ErrorDeConflicto(string mensaje) : base(mensaje)
    {
    }

    public override int CodigoEstado => 409;
    public override string Titulo => "Conflicto";
}

/// <summary>La cuenta ya tiene otra sesión activa y el cliente no pidió forzar el cierre.</summary>
public sealed class ErrorDeSesionActiva : ErrorDeAplicacion
{
    public ErrorDeSesionActiva(string mensaje) : base(mensaje)
    {
    }

    public override int CodigoEstado => 409;
    public override string Titulo => "Sesión activa";
}
