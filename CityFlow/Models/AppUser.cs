using System.Security.Cryptography;
using System.Text;

namespace CityFlow.Models
{
    /// <summary>
    /// Representa un usuario administrador del sistema CityFlow.
    /// Solo los administradores pueden crear o desactivar eventos de tráfico.
    /// Las contraseñas nunca se almacenan en texto plano, solo como hash SHA-256.
    /// </summary>
    public class AppUser
    {
        /// <summary>Identificador único del usuario (clave primaria).</summary>
        public int    Id           { get; set; }

        /// <summary>Nombre de usuario para iniciar sesión (único en el sistema).</summary>
        public string Username     { get; set; } = "";

        /// <summary>Hash SHA-256 de la contraseña, almacenado en hexadecimal minúscula.</summary>
        public string PasswordHash { get; set; } = "";

        /// <summary>
        /// Calcula el hash SHA-256 de una contraseña en texto plano.
        /// Se usa tanto al crear usuarios como al verificar credenciales en el login.
        /// </summary>
        /// <param name="password">Contraseña en texto plano a hashear.</param>
        /// <returns>Hash SHA-256 en formato hexadecimal minúscula.</returns>
        public static string Hash(string password) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))).ToLower();
    }
}
