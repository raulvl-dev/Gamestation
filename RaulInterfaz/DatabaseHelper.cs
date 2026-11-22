
using System;
using MySql.Data.MySqlClient;

namespace ProyectoRaul
{
    public class DatabaseHelper
    {
        private readonly string cadenaConexion =
            "Server=localhost;" +
            "Port=3306;" +
            "Database=raulinterfaces;" +
            "Uid=root;" +
            "Pwd=root1234;";

        // Comprobar las credenciales
        public bool ValidarUsuario(string usuario, string password)
        {
            using (MySqlConnection conexion =
                   new MySqlConnection(cadenaConexion))
            {
                conexion.Open();

                string consulta =
                    "SELECT COUNT(*) FROM Usuarios " +
                    "WHERE nombre_usuario = @usuario " +
                    "AND password = @password";

                using (MySqlCommand comando =
                       new MySqlCommand(consulta, conexion))
                {
                    comando.Parameters.AddWithValue("@usuario", usuario);
                    comando.Parameters.AddWithValue("@password", password);

                    int resultado = Convert.ToInt32(
                        comando.ExecuteScalar());

                    return resultado > 0;
                }
            }
        }

        // Registrar un usuario nuevo
        public void RegistrarUsuario(string usuario, string password)
        {
            using (MySqlConnection conexion =
                   new MySqlConnection(cadenaConexion))
            {
                conexion.Open();

                string consulta =
                    "INSERT INTO Usuarios (nombre_usuario, password) " +
                    "VALUES (@usuario, @password)";

                using (MySqlCommand comando =
                       new MySqlCommand(consulta, conexion))
                {
                    comando.Parameters.AddWithValue("@usuario", usuario);
                    comando.Parameters.AddWithValue("@password", password);

                    comando.ExecuteNonQuery();
                }
            }
        }
    }
}
