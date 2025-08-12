namespace SKumaradmin.Models
{
    public class EstimateModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string type { get; set; }
        public List<MyData> Results { get; set; } = new List<MyData>();
    }
    public class MyData
    {
        public string pickup { get; set; }
        public string state { get; set; }
        public string city { get; set; }
        public string phone { get; set; }
        public string name { get; set; }
        public string total_price { get; set; }
        public string custom_estimate_id { get; set; }
        public string orderdate { get; set; }
        public string SelectedId { get; set; }
        public string dispatched { get; set; }
        public string Remark { get; set; }
        public string address { get; set; }
        public string delivereddate { get; set; }
        public string status { get; set; }
        public string finalbill { get; set; }
        public string packagetype { get; set; }
        public string despatchDate { get; set; }
        public string email { get; set; }
        public string paymode { get; set; }
    }

    
}
