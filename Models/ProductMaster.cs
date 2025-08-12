using static System.Net.Mime.MediaTypeNames;
using System.Xml.Linq;

namespace SKumaradmin.Models
{
    public class ProductMaster
    {
        public IFormFile file { get; set; }
        public string Image { get; set; }
        public string code { get; set; }
        public string name { get; set; }
        public string packing_type { get; set; }
        public string price { get; set; }
        public string youtube_icon { get; set; }
        public bool is_out_of_stock { get; set; }
        public bool is_limit_applicable { get; set; }
        public int sellingprice { get; set; }
    }
}
