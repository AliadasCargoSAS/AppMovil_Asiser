namespace AsiserApp.Shared.Auth;

// Los números se guardan en la base: no cambiarlos. Superadministrador era Administrador, Planeación era Coordinador
// y Operativo era Auxiliar.
public enum Rol
{
    Superadministrador = 1,
    Planeacion = 2,
    Operativo = 3,
    Control = 4
}

[Flags]
public enum Permiso
{
    Ninguno = 0,
    VerTodosLosServicios = 1,
    GestionarServicios = 2,
    EjecutarServicios = 4,
    GestionarUsuarios = 8,
    Eliminar = 16,
    RegistrarServicios = 32,
    // Fecha de ingreso y salario del personal.
    EditarNomina = 64,
    // Valores y horarios de nocturno, dominical, festivo y horas extra.
    ConfigurarRecargos = 128,
    DescargarInformes = 256,
    // Volver a abrir un servicio cerrado o aprobado para corregirlo.
    ReabrirServicios = 512,
    // Módulo de recargos completos: todos los recargos y taxis por persona. Por ahora solo el superadministrador.
    VerRecargosCompletos = 1024
}

// Matriz única de permisos: la usan la API para autorizar y la app para mostrar u ocultar opciones.
public static class Permisos
{
    private const Permiso Operativo = Permiso.EjecutarServicios | Permiso.RegistrarServicios;
    private const Permiso Planeacion = Operativo | Permiso.VerTodosLosServicios | Permiso.GestionarServicios | Permiso.GestionarUsuarios;
    private const Permiso Control = Planeacion | Permiso.EditarNomina | Permiso.ConfigurarRecargos | Permiso.DescargarInformes;
    private const Permiso Todos = Control | Permiso.Eliminar | Permiso.ReabrirServicios | Permiso.VerRecargosCompletos;

    public static Permiso De(Rol rol) => rol switch
    {
        Rol.Superadministrador => Todos,
        Rol.Control => Control,
        Rol.Planeacion => Planeacion,
        Rol.Operativo => Operativo,
        _ => Permiso.Ninguno
    };

    public static bool Tiene(this Rol rol, Permiso permiso) => (De(rol) & permiso) == permiso;

    // Jerarquía para administrar usuarios: cada quien crea y edita personas de su nivel o inferior.
    // Solo el superadministrador maneja a otros superadministradores.
    public static int Nivel(this Rol rol) => rol switch
    {
        Rol.Superadministrador => 4,
        Rol.Control => 3,
        Rol.Planeacion => 2,
        Rol.Operativo => 1,
        _ => 0
    };

    public static bool PuedeAdministrar(this Rol quien, Rol otro) =>
        quien == Rol.Superadministrador || (quien.Tiene(Permiso.GestionarUsuarios) && otro != Rol.Superadministrador && otro.Nivel() <= quien.Nivel());

    public static string Nombre(this Rol rol) => rol switch
    {
        Rol.Superadministrador => "Superadministrador",
        Rol.Control => "Control",
        Rol.Planeacion => "Planeación",
        Rol.Operativo => "Operativo",
        _ => rol.ToString()
    };

    // Orden de mayor a menor para listas y filtros.
    public static IReadOnlyList<Rol> Orden { get; } = [Rol.Superadministrador, Rol.Control, Rol.Planeacion, Rol.Operativo];

    public static IReadOnlyList<string> Descripciones(Rol rol)
    {
        var lista = new List<string>();
        if (rol == Rol.Superadministrador) lista.Add("Puede hacer todo en la app");
        if (rol.Tiene(Permiso.VerTodosLosServicios)) lista.Add("Ver en el calendario todos los servicios, en cualquier estado");
        if (rol.Tiene(Permiso.GestionarServicios)) lista.Add("Crear, modificar y aprobar servicios; revisar recargos y taxis");
        else if (rol.Tiene(Permiso.EjecutarServicios)) lista.Add("Ejecutar los servicios programados, registrar los propios y ver su historial y recargos");
        if (rol.Tiene(Permiso.GestionarUsuarios)) lista.Add("Crear, activar e inactivar usuarios y clientes");
        if (rol.Tiene(Permiso.EditarNomina)) lista.Add("Editar fecha de ingreso y salario del personal");
        if (rol.Tiene(Permiso.ConfigurarRecargos)) lista.Add("Actualizar valores y horarios de los recargos");
        if (rol.Tiene(Permiso.DescargarInformes)) lista.Add("Descargar informes de servicios y de recargos para nómina");
        if (rol.Tiene(Permiso.ReabrirServicios)) lista.Add("Reabrir servicios cerrados o aprobados");
        if (rol.Tiene(Permiso.VerRecargosCompletos)) lista.Add("Ver y descargar los recargos completos de todo el personal");
        if (rol.Tiene(Permiso.Eliminar)) lista.Add("Eliminar usuarios y servicios");
        return lista;
    }
}
