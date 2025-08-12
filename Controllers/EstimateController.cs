using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using SKumaradmin.Models;
using SKumaradmin.Utility;
using System.Data;
using System.Linq;
using System.Text;


namespace SKumaradmin.Controllers
{
    [ServiceFilter(typeof(JwtAuthorizationFilter))]
    public class EstimateController : Controller
    {
        private readonly ILogger<EstimateController> _logger;
        private readonly IConfiguration _configuration;
        public EstimateController(ILogger<EstimateController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;

        }
        [HttpGet]
        public IActionResult Index()
        {
            
            ViewBag.Title = "Estimate";
            DateTime now = DateTime.Now;
            var monthstartdate = new DateTime(now.Year, now.Month, 1);
            var model = new EstimateModel
            {
                FromDate = monthstartdate.Date,
                ToDate = DateTime.Now.Date
            };
            return View(model);
        }

        [HttpPost]
        public IActionResult GetItems([FromForm] string startDate, [FromForm] string endDate, [FromForm] string type, IFormCollection form, int draw, int start, int length)
        {
            var searchValue = form["search[value]"];
            var orderColumn = form["order[0][column]"];
            var orderDirection = form["order[0][dir]"];
            var data = GetEstimateDetails(DateOnly.FromDateTime(Convert.ToDateTime(startDate)), DateOnly.FromDateTime(Convert.ToDateTime(endDate)),int.Parse(type));
            data.Wait();
            var filteredItems = data.Result.OrderByDescending(x => x.orderdate).ToList();
            if (!string.IsNullOrEmpty(searchValue))
            {
                filteredItems=filteredItems
             .Where(d => (d.custom_estimate_id?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
             || (d.name?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
             || (d.phone?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
             || (d.pickup?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
             || (d.state?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
             || (d.city?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
             || (d.total_price?.ToLower() ?? "").Contains(searchValue.ToString().ToLower()))
    .ToList();
            }
            if (length != -1)
            {
                filteredItems = filteredItems.Skip(start).Take(length).ToList();
            }
            if (int.TryParse(orderColumn, out var columnIndex))
            {
                
                switch (columnIndex)
                {
                    case 0:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.custom_estimate_id).ToList() : filteredItems.OrderByDescending(d => d.custom_estimate_id).ToList();
                        break;
                    case 1:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.name).ToList() : filteredItems.OrderByDescending(d => d.name).ToList();
                        break;
                    case 2:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.phone).ToList() : filteredItems.OrderByDescending(d => d.phone).ToList();
                        break;
                    case 3:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.total_price).ToList() : filteredItems.OrderByDescending(d => d.total_price).ToList();
                        break;
                    case 4:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.state).ToList() : filteredItems.OrderByDescending(d => d.state).ToList();
                        break;
                    case 5:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.city).ToList() : filteredItems.OrderByDescending(d => d.city).ToList();
                        break;
                    case 6:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.pickup).ToList() : filteredItems.OrderByDescending(d => d.pickup).ToList();
                        break;
                    case 7:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.orderdate).ToList() : filteredItems.OrderByDescending(d => d.orderdate).ToList();
                        break;
                    case 8:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.dispatched).ToList() : filteredItems.OrderByDescending(d => d.dispatched).ToList();
                        break;

                }
            }
            
            return Json(new
            {
                draw = draw,
                recordsTotal = data.Result.Count,
                recordsFiltered = data.Result.Count,
                data = filteredItems
            });
        }
        [HttpPost]        
        
        public IActionResult ExportCsv([FromBody]EstimateModel model)
        {

            var data = GetEstimateDetails(DateOnly.FromDateTime(model.FromDate.Value), DateOnly.FromDateTime(model.ToDate.Value),int.Parse(model.type));
            var csv = new StringBuilder();
            csv.AppendLine("Estimate,Name,Phone,Total,Bill Amount,Address,State,City,Transport,Ordered Date,Dispatched Date,Delivered Date,Status,Remark");
            foreach (var item in data.Result)
            {
                csv.AppendLine($"{item.custom_estimate_id.Replace("\n","")},{item.name},{item.phone},{item.total_price},{item.finalbill},{item.address},{item.state},{item.city},{item.pickup},{item.orderdate:yyyy-MM-dd},{item.dispatched:yyyy-MM-dd},{item.delivereddate:yyyy-MM-dd},{GetStatusDetails(int.Parse(item.SelectedId))},{item.Remark}");
            }
            var response = new
            {
                Success = true,
                Message = csv.ToString()
            };

            return Json(response);
        }

        [HttpPost]
        public IActionResult UpdataData([FromBody] MyData data)
        {

            var result = Updatecommad(data.state,data.city, (data.finalbill==("")?0:(int.Parse(data.finalbill))),data.email,data.paymode,data.despatchDate, int.Parse(data.SelectedId), data.custom_estimate_id, data.Remark, data.pickup, data.packagetype);
            var response = new
            {
                Success = result,
                Message = result == true ? "Data submitted successfully!" : ""
            };

            return Json(response);
        }
        public bool Updatecommad(string state, string city,int bill, string email,string paymode,string despatchDate, int status,string id,string remark, string pickup, string packagetype)
        {
            try
            {
                var sqlUpdate = "UPDATE Estimate SET State=@state,City=@city,Pickup=@pickup,Final_bill=@bill,Landmark=@remark,Package_type=@packagetype,Email=@email,Paymode=@paymode,Delivery_date=@dispatched,";
                if (status == 2)
                {
                    sqlUpdate = sqlUpdate+"Status=@status,Paiddate=@date WHERE Custom_estimate_id = @id";
                }
                else if (status == 3)
                {
                    sqlUpdate = sqlUpdate+"Status=@status,Dispatcheddate=@date WHERE Custom_estimate_id = @id";
                   
                }
                else if (status == 4)
                {
                    sqlUpdate = sqlUpdate+"Status=@status,Delivereddate=@date WHERE Custom_estimate_id = @id";
                    
                }
                else
                {
                    sqlUpdate = sqlUpdate+ "Status=@status WHERE Custom_estimate_id = @id";
                }
                var connString = _configuration.GetConnectionString("DefaultConnection");

                using (var conn = new NpgsqlConnection(connString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(sqlUpdate, conn))
                    {
                        cmd.Parameters.AddWithValue("state", state);
                        cmd.Parameters.AddWithValue("city", city);
                        cmd.Parameters.AddWithValue("pickup", pickup);
                        cmd.Parameters.AddWithValue("bill", bill);
                        cmd.Parameters.AddWithValue("remark", remark);
                        cmd.Parameters.AddWithValue("packagetype", string.IsNullOrEmpty(packagetype)? "Normal Packing":packagetype);
                        cmd.Parameters.AddWithValue("email", email);
                        cmd.Parameters.AddWithValue("paymode", string.IsNullOrEmpty(paymode)?"Cash":paymode);
                        cmd.Parameters.AddWithValue("dispatched", despatchDate);

                        cmd.Parameters.AddWithValue("status", status);
                        if (status == 2 || status == 3 || status == 4)
                        {
                            cmd.Parameters.AddWithValue("date", DateOnly.FromDateTime(DateTime.Now));
                        }
                        cmd.Parameters.AddWithValue("id", id);
                        int affectedRows = cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
       
        public async Task<List<MyData>> GetEstimateDetails(DateOnly from, DateOnly to,int type)
        {
            List<MyData> datalist = new List<MyData>();
            await using var connection = new NpgsqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await connection.OpenAsync();
            string query = string.Empty;
            if (type >= 0)
            {
                query = "SELECT Custom_estimate_id,Name,Phone,Total_price,State,City,Pickup,Created_at,Status,Dispatcheddate,Landmark,Delivereddate,Address,Final_bill,Package_type,Delivery_date,Email,Paymode FROM Estimate where created_at::DATE BETWEEN '" + from.ToString("MM/dd/yyyy").Replace("-", "/") + "' AND '" + to.ToString("MM/dd/yyyy").Replace("-", "/") + "' and status in ("+type+") order by created_at desc";
            }
            else
            {
                query = "SELECT Custom_estimate_id,Name,Phone,Total_price,State,City,Pickup,Created_at,Status,Dispatcheddate,Landmark,Delivereddate,Address,Final_bill,Package_type,Delivery_date,Email,Paymode FROM Estimate where created_at::DATE BETWEEN '" + from.ToString("MM/dd/yyyy").Replace("-", "/") + "' AND '" + to.ToString("MM/dd/yyyy").Replace("-", "/") + "' and status not in (5,6) order by created_at desc";
            }
            
            await using var command = new NpgsqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var data = new MyData
                {
                    custom_estimate_id = reader.IsDBNull(0) ? null : reader.GetString(0),
                    name = reader.IsDBNull(1) ? null : reader.GetString(1),
                    phone = reader.IsDBNull(2) ? null : reader.GetString(2),
                    total_price = reader.IsDBNull(3) ? null : (reader.GetInt64(3)).ToString(),
                    state = reader.IsDBNull(4) ? null : reader.GetString(4),
                    city = reader.IsDBNull(5) ? null : reader.GetString(5),
                    pickup = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    orderdate = reader.GetDateTime(7).ToString("yyyy-MM-dd"),
                    SelectedId= reader.GetInt16(8).ToString(),
                    dispatched= reader.IsDBNull(9) ? null : (reader.GetDateTime(9).ToString("yyyy-MM-dd")),
                    Remark = reader.IsDBNull(10) ? "" : reader.GetString(10),
                    delivereddate= reader.IsDBNull(11) ? null : (reader.GetDateTime(11).ToString("yyyy-MM-dd")),
                    address= reader.IsDBNull(12) ? "" : reader.GetString(12),
                    status = GetStatusDetails(reader.GetInt16(8)),
                    finalbill= reader.IsDBNull(13) ? null : (reader.GetInt64(13)).ToString(),
                    packagetype= reader.IsDBNull(14) ? "Normal Packing" : (reader.GetString(14)).ToString(),
                    despatchDate= reader.IsDBNull(15) ? null : reader.GetString(15),
                    email=reader.IsDBNull(16) ? "" : reader.GetString(16),
                    paymode = reader.IsDBNull(17) ? "Cash" : reader.GetString(17)
                };

                datalist.Add(data);
            }
            return datalist;

        }

        public string GetStatusDetails(int SelectedId)
        {
            if (SelectedId == 0)
            {
                return "Pending";
            }
            if (SelectedId == 1)
            {
                return "Confirmed";
            }
            if (SelectedId == 2)
            {
                return "Paid";
            }
            if (SelectedId == 3)
            {
                return "Dispatched";
            }
            if (SelectedId == 4)
            {
                return "Delivered";
            }
            if (SelectedId == 5)
            {
                return "No Response";
            }
            if (SelectedId == 6)
            {
                return "Dummy";
            }
            if (SelectedId == 7)
            {
                return "Rejected";
            }
            if (SelectedId == 8)
            {
                return "On Hold";
            }
            if (SelectedId == 8)
            {
                return "Negotiation";
            }
            if (SelectedId == 10)
            {
                return "Others";
            }
            if (SelectedId == 11)
            {
                return "Print";
            }
            if (SelectedId == 12)
            {
                return "Packed";
            }
            return "Pending";
           
        }
    }
}
