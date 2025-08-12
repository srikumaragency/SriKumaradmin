namespace SKumaradmin.Models
{
    public class EnquiryModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public List<MyEnquiryModel> Results { get; set; } = new List<MyEnquiryModel>();
    }
    public class MyEnquiryModel
    {
        public string id { get; set; }

        public string phone { get; set; }
        public string name { get; set; }

        public string createddate { get; set; }
        public string SelectedId { get; set; }

    }
}
