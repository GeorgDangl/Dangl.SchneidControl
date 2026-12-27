using System.ComponentModel.DataAnnotations;

namespace Dangl.SchneidControl.Models.Controllers.Status
{
    public class Status
    {
        [Required]
        public bool IsHealthy { get; set; }
    }
}
