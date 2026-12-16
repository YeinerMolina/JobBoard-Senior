using JobBoard.Common.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web.Mvc;

namespace JobBoard.Web.Models.ViewModels.Recruiter
{
    public class JobOfferForm
    {
        // En el navegador, [Required] acepta textos formados solo por espacios.
        private const string NotBlankPattern = @"^\s*\S[\s\S]*$";

        public int Id { get; set; }

        [Required(ErrorMessage = "Ingrese el título.")]
        [RegularExpression(NotBlankPattern, ErrorMessage = "Ingrese el título.")]
        [StringLength(120, ErrorMessage = "El título no puede superar los {1} caracteres.")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Ingrese la descripción.")]
        [RegularExpression(NotBlankPattern, ErrorMessage = "Ingrese la descripción.")]
        [StringLength(4000, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Ingrese la ubicación.")]
        [RegularExpression(NotBlankPattern, ErrorMessage = "Ingrese la ubicación.")]
        [StringLength(120, ErrorMessage = "La ubicación no puede superar los {1} caracteres.")]
        public string Location { get; set; }

        public decimal Salary { get; set; }

        [Required(ErrorMessage = "Seleccione un tipo de contrato.")]
        [Range((int)ContractType.FullTime, (int)ContractType.Contractor, ErrorMessage = "Seleccione un tipo de contrato.")]
        public ContractType ContractType { get; set; }

        public bool IsActive { get; set; } = true;

        // Texto base64: el enlazador de byte[] lanza una excepción si el valor recibido no es base64.
        public string RowVersion { get; set; }

        public IEnumerable<SelectListItem> ContractTypeOptions =>
            Enum.GetValues(typeof(ContractType)).Cast<ContractType>()
                .Where(x => x != ContractType.Undefined)
                .Select(x => new SelectListItem { Text = x.GetDisplayName(), Value = ((int)x).ToString() });
    }
}