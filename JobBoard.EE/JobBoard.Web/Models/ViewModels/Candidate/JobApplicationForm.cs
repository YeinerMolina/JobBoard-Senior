using System.ComponentModel.DataAnnotations;

namespace JobBoard.Web.Models.ViewModels.Candidate
{
    public class JobApplicationForm
    {
        // [EmailAddress] de .NET Framework acepta espacios y dominios sin punto, como "ana perez@correo".
        // Se admiten espacios alrededor porque el servicio recorta el correo antes de guardarlo.
        // Acepta el correo en blanco para que solo [Required] lo rechace; el orden de los errores no está garantizado.
        private const string EmailPattern = @"^\s*([^@\s]+@[^@\s.]+(\.[^@\s.]+)+)?\s*$";

        public int JobOfferId { get; set; }

        // [Required] también rechaza los textos formados solo por espacios.
        [Required(ErrorMessage = "Ingresa tu nombre.")]
        [StringLength(120, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Ingresa tu correo.")]
        [StringLength(254, ErrorMessage = "El correo no puede superar los {1} caracteres.")]
        [RegularExpression(EmailPattern, ErrorMessage = "Ingresa un correo válido.")]
        public string Email { get; set; }
    }
}
