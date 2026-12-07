using GameStation.Componentes;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace GameStation.Data
{
    public partial class DatabaseHelper
    {
        private readonly string cadenaConexion =
            "Server=localhost;" +
            "Port=3306;" +
            "Database=gamestation;" +
            "Uid=root;" +
            "Pwd=root1234;";

        private MySqlConnection ObtenerConexion()
        {
            return new MySqlConnection(cadenaConexion);
        }

        public bool ValidarUsuario(string usuario, string password)
        {
            using var conexion = ObtenerConexion();
            conexion.Open();

            const string consulta =
                "SELECT COUNT(*) FROM Usuarios " +
                "WHERE nombre_usuario = @usuario " +
                "AND password = @password";

            using var comando = new MySqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@usuario", usuario);
            comando.Parameters.AddWithValue("@password", password);

            int resultado = Convert.ToInt32(comando.ExecuteScalar());
            return resultado > 0;
        }

        public void RegistrarUsuario(string usuario, string password)
        {
            using var conexion = ObtenerConexion();
            conexion.Open();

            const string consulta =
                "INSERT INTO Usuarios (nombre_usuario, password) " +
                "VALUES (@usuario, @password)";

            using var comando = new MySqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@usuario", usuario);
            comando.Parameters.AddWithValue("@password", password);

            comando.ExecuteNonQuery();
        }

        public async Task<List<Juego>> ObtenerJuegosAsync()
        {
            var juegos = new List<Juego>();

            using var conn = ObtenerConexion();
            await conn.OpenAsync();

            const string sql = @"
                SELECT id, titulo, plataforma, precio, imagen_grid, imagen_banner
                FROM Juegos
                ORDER BY id;";

            using var cmd = new MySqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                juegos.Add(new Juego
                {
                    Id = reader.GetInt32("id"),
                    Titulo = reader.GetString("titulo"),
                    Plataforma = reader.GetString("plataforma"),
                    Precio = reader.GetDecimal("precio"),
                    ImagenGrid = reader.GetString("imagen_grid"),
                    ImagenBanner = reader.GetString("imagen_banner")
                });
            }

            return juegos;
        }

        public async Task<List<Juego>> ObtenerBibliotecaUsuarioAsync(string nombreUsuario)
        {
            var juegos = new List<Juego>();

            using var conn = ObtenerConexion();
            await conn.OpenAsync();

            const string sql = @"
                SELECT j.id, j.titulo, j.plataforma, j.precio, j.imagen_grid, j.imagen_banner
                FROM BibliotecaUsuario bu
                INNER JOIN Usuarios u ON u.id = bu.usuario_id
                INNER JOIN Juegos j ON j.id = bu.juego_id
                WHERE u.nombre_usuario = @usuario
                ORDER BY j.titulo;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@usuario", nombreUsuario);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                juegos.Add(new Juego
                {
                    Id = reader.GetInt32("id"),
                    Titulo = reader.GetString("titulo"),
                    Plataforma = reader.GetString("plataforma"),
                    Precio = reader.GetDecimal("precio"),
                    ImagenGrid = reader.GetString("imagen_grid"),
                    ImagenBanner = reader.GetString("imagen_banner")
                });
            }

            return juegos;
        }

        public async Task<List<CarritoEventArgs>> ObtenerCarritoUsuarioAsync(string nombreUsuario)
        {
            var items = new List<CarritoEventArgs>();

            using var conn = ObtenerConexion();
            await conn.OpenAsync();

            const string sql = @"
                SELECT c.id, j.id AS juego_id, j.titulo, j.plataforma, j.precio
                FROM CarritoUsuario c
                INNER JOIN Usuarios u ON u.id = c.usuario_id
                INNER JOIN Juegos j ON j.id = c.juego_id
                WHERE u.nombre_usuario = @usuario
                ORDER BY c.id;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@usuario", nombreUsuario);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new CarritoEventArgs(
                    reader.GetInt32("juego_id"),
                    reader.GetString("titulo"),
                    reader.GetString("plataforma"),
                    reader.GetDecimal("precio")));
            }

            return items;
        }

        public async Task GuardarCarritoUsuarioAsync(string nombreUsuario, IEnumerable<CarritoEventArgs> items)
        {
            using var conn = ObtenerConexion();
            await conn.OpenAsync();

            using var tx = await conn.BeginTransactionAsync();
            try
            {
                const string sqlBorrar = @"
                    DELETE c FROM CarritoUsuario c
                    INNER JOIN Usuarios u ON u.id = c.usuario_id
                    WHERE u.nombre_usuario = @usuario;";

                using (var cmdBorrar = new MySqlCommand(sqlBorrar, conn, (MySqlTransaction)tx))
                {
                    cmdBorrar.Parameters.AddWithValue("@usuario", nombreUsuario);
                    await cmdBorrar.ExecuteNonQueryAsync();
                }

                const string sqlInsertar = @"
                    INSERT INTO CarritoUsuario (usuario_id, juego_id)
                    SELECT id, @juegoId
                    FROM Usuarios
                    WHERE nombre_usuario = @usuario;";

                foreach (CarritoEventArgs item in items)
                {
                    using var cmdInsertar = new MySqlCommand(sqlInsertar, conn, (MySqlTransaction)tx);
                    cmdInsertar.Parameters.AddWithValue("@usuario", nombreUsuario);
                    cmdInsertar.Parameters.AddWithValue("@juegoId", item.JuegoId);
                    await cmdInsertar.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public async Task ComprarCarritoUsuarioAsync(string nombreUsuario, IEnumerable<CarritoEventArgs> items)
        {
            var lista = items.ToList();
            if (lista.Count == 0)
            {
                return;
            }

            using var conn = ObtenerConexion();
            await conn.OpenAsync();

            using var tx = await conn.BeginTransactionAsync();
            try
            {
                var duplicados = new List<string>();

                const string sqlExisteEnBiblioteca = @"
                    SELECT COUNT(*)
                    FROM BibliotecaUsuario bu
                    INNER JOIN Usuarios u ON u.id = bu.usuario_id
                    WHERE u.nombre_usuario = @usuario
                      AND bu.juego_id = @juegoId;";

                foreach (var grupo in lista.GroupBy(i => i.JuegoId))
                {
                    using var cmdExiste = new MySqlCommand(sqlExisteEnBiblioteca, conn, (MySqlTransaction)tx);
                    cmdExiste.Parameters.AddWithValue("@usuario", nombreUsuario);
                    cmdExiste.Parameters.AddWithValue("@juegoId", grupo.Key);

                    int count = Convert.ToInt32(await cmdExiste.ExecuteScalarAsync());
                    if (count > 0)
                    {
                        duplicados.Add(grupo.First().Titulo);
                    }
                }

                if (duplicados.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"Ya tienes en tu biblioteca: {string.Join(", ", duplicados)}.");
                }

                const string sqlBiblioteca = @"
                    INSERT INTO BibliotecaUsuario (usuario_id, juego_id)
                    SELECT id, @juegoId
                    FROM Usuarios
                    WHERE nombre_usuario = @usuario;";

                foreach (int juegoId in lista.Select(i => i.JuegoId).Distinct())
                {
                    using var cmdBib = new MySqlCommand(sqlBiblioteca, conn, (MySqlTransaction)tx);
                    cmdBib.Parameters.AddWithValue("@usuario", nombreUsuario);
                    cmdBib.Parameters.AddWithValue("@juegoId", juegoId);
                    await cmdBib.ExecuteNonQueryAsync();
                }

                const string sqlLimpiarCarrito = @"
                    DELETE c FROM CarritoUsuario c
                    INNER JOIN Usuarios u ON u.id = c.usuario_id
                    WHERE u.nombre_usuario = @usuario;";

                using (var cmdLimpiar = new MySqlCommand(sqlLimpiarCarrito, conn, (MySqlTransaction)tx))
                {
                    cmdLimpiar.Parameters.AddWithValue("@usuario", nombreUsuario);
                    await cmdLimpiar.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
    }
}