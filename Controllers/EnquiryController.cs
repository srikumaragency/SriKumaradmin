using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using SKumaradmin.Models;
using SKumaradmin.Utility;
using System.Text;

namespace SKumaradmin.Controllers
{
    [ServiceFilter(typeof(JwtAuthorizationFilter))]
    public class EnquiryController : Controller
    {
        private readonly IConfiguration _configuration;

        public EnquiryController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public IActionResult Index()
        {
            ViewBag.Title = "Enquiry";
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
            var data = GetEstimateDetails(DateOnly.FromDateTime(Convert.ToDateTime(startDate)), DateOnly.FromDateTime(Convert.ToDateTime(endDate)), int.Parse(type));
            data.Wait();
            var filteredItems = data.Result;
            if (length != -1)
            {
                filteredItems = filteredItems.Skip(start).Take(length).ToList();
            }
            if (!string.IsNullOrEmpty(searchValue))
            {
                
                filteredItems = filteredItems.Where(d => (d.name?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
                 || (d.phone?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())
                 || (d.createddate?.ToLower() ?? "").Contains(searchValue.ToString().ToLower())).ToList();
            }
            if (int.TryParse(orderColumn, out var columnIndex))
            {
                switch (columnIndex)
                {
                    case 0:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.id).ToList() : filteredItems.OrderByDescending(d => d.id).ToList();
                        break;
                    case 1:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.name).ToList() : filteredItems.OrderByDescending(d => d.name).ToList();
                        break;
                    case 2:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.phone).ToList() : filteredItems.OrderByDescending(d => d.phone).ToList();
                        break;
                    case 3:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.createddate).ToList() : filteredItems.OrderByDescending(d => d.createddate).ToList();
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

            var data = GetEstimateDetails(DateOnly.FromDateTime(model.FromDate.Value), DateOnly.FromDateTime(model.ToDate.Value), int.Parse(model.type));
            var csv = new StringBuilder();
            csv.AppendLine("Name,Mobile,Enquiry On,Status");
            foreach (var item in data.Result)
            {
                csv.AppendLine($"{item.name},{item.phone},{item.createddate:yyyy-MM-dd},{GetStatusDetails(int.Parse(item.SelectedId))}");
            }
            var response = new
            {
                Success = true,
                Message = csv.ToString()
            };

            return Json(response);
        }

        public bool Updatecommad(int status, string id)
        {
            try
            {
                var sqlUpdate = "UPDATE Enquiry SET Status = @status,Updated_at=@date WHERE Id = @id";

                var connString = _configuration.GetConnectionString("DefaultConnection");

                using (var conn = new NpgsqlConnection(connString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(sqlUpdate, conn))
                    {
                        cmd.Parameters.AddWithValue("status", status);
                        cmd.Parameters.AddWithValue("date", DateTime.Now);
                        cmd.Parameters.AddWithValue("id", int.Parse(id));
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
        [HttpPost]
        public IActionResult UpdataData([FromBody] MyData data)
        {

            var result = Updatecommad(int.Parse(data.SelectedId), data.custom_estimate_id);
            var response = new
            {
                Success = result,
                Message = result == true ? "Data submitted successfully!" : ""
            };

            return Json(response);
        }
        public async Task<List<MyEnquiryModel>> GetEstimateDetails(DateOnly from, DateOnly to, int type)
        {
            List<MyEnquiryModel> datalist = new List<MyEnquiryModel>();
            await using var connection = new NpgsqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await connection.OpenAsync();
            string query = string.Empty;
            if (type >= 0)
            {
                query = "SELECT Id,Name,Phone,Created_at,Status FROM Enquiry where created_at::DATE BETWEEN '" + from.ToString("MM/dd/yyyy").Replace("-", "/") + "' AND '" + to.ToString("MM/dd/yyyy").Replace("-", "/") + "' and Status in ("+type+") order by created_at desc";
            }
            else
            {
                query = "SELECT Id,Name,Phone,Created_at,Status FROM Enquiry where created_at::DATE BETWEEN '" + from.ToString("MM/dd/yyyy").Replace("-", "/") + "' AND '" + to.ToString("MM/dd/yyyy").Replace("-", "/") + "' order by created_at desc";
            }
            await using var command = new NpgsqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var data = new MyEnquiryModel
                {
                   id = reader.GetInt16(0).ToString(),
                    name = reader.IsDBNull(1) ? null : reader.GetString(1),
                    phone = reader.IsDBNull(2) ? null : reader.GetString(2),
                    createddate = reader.IsDBNull(3) ? null : (reader.GetDateTime(3).ToString("yyyy-MM-dd")),
                    SelectedId = reader.GetInt16(4).ToString(),
                    
                };

                datalist.Add(data);
            }
            return datalist;

        }

        public string GetStatusDetails(int SelectedId)
        {
            if (SelectedId == 0)
            {
                return "Enquiry";
            }
            if (SelectedId == 1)
            {
                return "Positive Lead";
            }
            if (SelectedId == 2)
            {
                return "Booked";
            }
            if (SelectedId == 3)
            {
                return "Call Me Later";
            }
            if (SelectedId == 4)
            {
                return "No Response";
            }
            if (SelectedId == 5)
            {
                return "Dummy";
            }
            if (SelectedId == 6)
            {
                return "Fake";
            }
            if (SelectedId == 7)
            {
                return "On Hold";
            }
            if (SelectedId == 8)
            {
                return "Negotiation";
            }
            if (SelectedId == 9)
            {
                return "Others";
            }
            return "Enquiry";

        }
    }
}
