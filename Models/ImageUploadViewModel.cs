using System.ComponentModel.DataAnnotations;

namespace SKumaradmin.Models
{
    public class ImageUploadViewModel
    {
        public string ExistingImageUrl { get; set; } // URL or path of the existing image

        public IFormFile NewImage { get; set; }
    }
}
