using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Npgsql;
using SKumaradmin.Models;
using SKumaradmin.Utility;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace SKumaradmin.Controllers
{
    [ServiceFilter(typeof(JwtAuthorizationFilter))]
    public class ProductController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductController(IConfiguration configuration, IWebHostEnvironment webHostEnvironment)
        {
            _configuration = configuration;
            _webHostEnvironment = webHostEnvironment;
        }
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult AddProduct()
        {
            ProductMaster datalist = new ProductMaster();
            return View(datalist);
        }
        [HttpPost]
        public IActionResult GetItems(IFormCollection form, int draw, int start, int length)
        {
            var searchValue = form["search[value]"];
            var orderColumn = form["order[0][column]"];
            var orderDirection = form["order[0][dir]"];
            var data = GetProductDetails();
            data.Wait();
            var filteredItems = data.Result;
            if (length != -1)
            {
                filteredItems = filteredItems.Skip(start).Take(length).ToList();
            }
            if (!string.IsNullOrEmpty(searchValue))
            {
                filteredItems = filteredItems.Where(d => d.Image.Contains(searchValue) || d.code.Contains(searchValue) || d.name.Contains(searchValue) || d.price.Contains(searchValue)).ToList();
            }
            if (int.TryParse(orderColumn, out var columnIndex))
            {
                switch (columnIndex)
                {
                    case 0:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.Image).ToList() : filteredItems.OrderByDescending(d => d.Image).ToList();
                        break;
                    case 1:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.code).ToList() : filteredItems.OrderByDescending(d => d.code).ToList();
                        break;
                    case 2:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.name).ToList() : filteredItems.OrderByDescending(d => d.name).ToList();
                        break;
                    case 3:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.packing_type).ToList() : filteredItems.OrderByDescending(d => d.packing_type).ToList();
                        break;
                    case 4:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.price).ToList() : filteredItems.OrderByDescending(d => d.price).ToList();
                        break;
                    case 5:
                        filteredItems = orderDirection == "asc" ? filteredItems.OrderBy(d => d.youtube_icon).ToList() : filteredItems.OrderByDescending(d => d.youtube_icon).ToList();
                        break;


                }
            }
            return Json(new
            {
                draw = draw,
                recordsTotal = data.Result.Count,
                recordsFiltered = filteredItems.Count,
                data = filteredItems
            });
        }

        public async Task<List<ProductMaster>> GetProductDetails()
        {
            List<ProductMaster> datalist = new List<ProductMaster>();
            await using var connection = new NpgsqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await connection.OpenAsync();
            string query = "SELECT Image,Code,Name,Packing_type,Price,Video_url,Is_limit_applicable,Is_out_of_stock from Product_master order by created_at asc";
            await using var command = new NpgsqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                try
                {
                    var data = new ProductMaster
                    {
                        Image = reader.GetString(0).ToString(),
                        code = reader.GetInt16(1).ToString(),
                        name = reader.GetString(2),
                        packing_type = reader.GetString(3),
                        price = reader.GetInt16(4).ToString(),
                        youtube_icon = reader.IsDBNull(5) ? null : reader.GetString(5),
                        is_limit_applicable=reader.GetBoolean(6),
                        is_out_of_stock=reader.GetBoolean(7)
                    };
                    datalist.Add(data);
                }
                catch(Exception ex)
                {
                }
                
            }
            return datalist;

        }
        public async Task<ProductMaster> GetProductDetailsbyID(int productcode)
        {
            ProductMaster datalist =new ProductMaster();
            await using var connection = new NpgsqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await connection.OpenAsync();
            string query = "SELECT Image,Code,Name,Packing_type,Price,Video_url,Is_limit_applicable,Is_out_of_stock from Product_master where Code=" + productcode + " order by created_at asc";
            await using var command = new NpgsqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                try

                { 
                    double sealprice = (reader.GetInt16(4) * 0.19);
                    datalist = new ProductMaster
                    {
                        Image = "https://www.srikumarcrackers.com/api/image/gallery/"+reader.GetString(0).ToString(),
                        code = reader.GetInt16(1).ToString(),
                        name = reader.GetString(2),
                        packing_type = reader.GetString(3),
                        price = reader.GetInt16(4).ToString(),
                        youtube_icon = reader.IsDBNull(5) ? null : reader.GetString(5),
                        is_limit_applicable = reader.GetBoolean(6),
                        is_out_of_stock = reader.GetBoolean(7),
                         sellingprice = (sealprice % 1 > 0.5) ? (int)Math.Ceiling(sealprice) : (int)Math.Floor(sealprice)
                };
            }
                catch (Exception ex)
                {
            }

            }
            return datalist;

        }

        [HttpPost]
        public async Task<IActionResult> Addnewproduct(IFormFile file, string code, string name, string packing_type, string price, string youtube_icon, bool is_out_of_stock, bool is_limit_applicable)
        {
            if (file == null)
            {
                bool result = InsertCommand(name, packing_type, price, youtube_icon != null ? youtube_icon : "",null, is_out_of_stock, is_limit_applicable);
                if (result)
                {
                    return Json(new { success = true, message = "Product added successfully!" });
                }
            }
            else
            {
                try
                {
                    // Save file to local storage
                    var uploadsFolder = Path.Combine(_webHostEnvironment.ContentRootPath, "..", "sri_kumar_crackers_api-main", "public", "asset", "gallery");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = file.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    bool result = InsertCommand(name, packing_type, price, youtube_icon != null ? youtube_icon : "", file.FileName, is_out_of_stock, is_limit_applicable);
                    if (result)
                    {
                        return Json(new { success = true, message = "Product added successfully!" });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Failed to add the product." });
                }
            }
            return Json(new { success = false, message = "Failed to add the product." });
        }
        [HttpPost]
        public async Task<IActionResult> UpdateProduct(IFormFile file, string code, string name, string packing_type, string price, string youtube_icon,bool is_out_of_stock,bool is_limit_applicable)
        {
            if (file == null)
            {
                bool result = Updatecommad(name, packing_type, price, youtube_icon!=null? youtube_icon:"", int.Parse(code), null, is_out_of_stock, is_limit_applicable);
                if (result)
                {
                    return Json(new { success = true, message = "Product updated successfully!" });
                }
            }
            else
            {
                try
                {
                    // Save file to local storage
                    var uploadsFolder = Path.Combine(_webHostEnvironment.ContentRootPath, "..", "sri_kumar_crackers_api-main", "public", "asset", "gallery");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = file.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    bool result = Updatecommad(name, packing_type, price, youtube_icon != null ? youtube_icon : "", int.Parse(code), file.FileName, is_out_of_stock, is_limit_applicable);
                    if (result)
                    {
                        return Json(new { success = true, message = "Product updated successfully!" });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Failed to update the product." });
                }
            }
            return Json(new { success = false, message = "Failed to update the product." });

        }
        public bool InsertCommand(string name, string packing_type, string price, string youtube_icon, string image, bool is_out_of_stock, bool is_limit_applicable)
        {
            try
            {
                long rowCount = 0;
                long code = 0;
                var connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn11 = new NpgsqlConnection(connString))
                {
                    conn11.Open();
                    string sql = $"SELECT MAX(code) FROM Product_master";
                    using (var cmd = new NpgsqlCommand(sql, conn11))
                    {
                        try
                        {
                            // Execute the command and retrieve the count
                            code = (int)cmd.ExecuteScalar();

                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error: {ex.Message}");
                        }
                    }
                    string sql1 = $"SELECT COUNT(*) FROM Product_master";
                    using (var cmd = new NpgsqlCommand(sql1, conn11))
                    {
                        try
                        {
                            // Execute the command and retrieve the count
                            rowCount = (long)cmd.ExecuteScalar();

                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error: {ex.Message}");
                        }
                    }
                }
                    var sqlUpdate = string.Empty;
                if (image == null)
                {
                    sqlUpdate = "INSERT INTO Product_master (id,name,Updated_at,Packing_type,Price,Video_url,Is_limit_applicable,Is_out_of_stock,Code) VALUES (@id,@name,@date,@type,@price,@link,@islimit,@isstock,@code)";

                }
                else
                {
                    sqlUpdate = "INSERT INTO Product_master (id,name,Updated_at,Packing_type,Price,Video_url,Image,Is_limit_applicable,Is_out_of_stock,Code) VALUES (@id,@name,@date,@type,@price,@link,@image,@islimit,@isstock,@code)";
                }

                

                using (var conn = new NpgsqlConnection(connString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(sqlUpdate, conn))
                    {
                        cmd.Parameters.AddWithValue("id", rowCount+1);
                        cmd.Parameters.AddWithValue("name", name);
                        cmd.Parameters.AddWithValue("date", DateTime.Now);
                        cmd.Parameters.AddWithValue("type", packing_type);
                        cmd.Parameters.AddWithValue("price", int.Parse(price));
                        cmd.Parameters.AddWithValue("link", youtube_icon);
                        if (image != null)
                        {
                            cmd.Parameters.AddWithValue("image", image);
                        }
                        cmd.Parameters.AddWithValue("islimit", is_limit_applicable);
                        cmd.Parameters.AddWithValue("isstock", is_out_of_stock);
                        cmd.Parameters.AddWithValue("code", code+1);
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

        public bool Updatecommad(string name, string packing_type, string price, string youtube_icon,int code,string image, bool is_out_of_stock, bool is_limit_applicable)
        {
            try
            {
                var sqlUpdate = string.Empty;
                if (image == null)
                {
                    sqlUpdate = "UPDATE Product_master SET name = @name,Updated_at=@date,Packing_type=@type,Price=@price,Video_url=@link,Is_limit_applicable=@islimit,Is_out_of_stock=@isstock WHERE Code = @id";

                }
                else
                {
                    sqlUpdate = "UPDATE Product_master SET name = @name,Updated_at=@date,Packing_type=@type,Price=@price,Video_url=@link,Image=@image,Is_limit_applicable=@islimit,Is_out_of_stock=@isstock WHERE Code = @id";
                }

                var connString = _configuration.GetConnectionString("DefaultConnection");

                using (var conn = new NpgsqlConnection(connString))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(sqlUpdate, conn))
                    {
                        cmd.Parameters.AddWithValue("name", name);
                        cmd.Parameters.AddWithValue("date", DateTime.Now);
                        cmd.Parameters.AddWithValue("type", packing_type);
                        cmd.Parameters.AddWithValue("price", int.Parse(price));
                        cmd.Parameters.AddWithValue("link", youtube_icon);
                        if (image != null)
                        {
                            cmd.Parameters.AddWithValue("image", image);
                        }
                        cmd.Parameters.AddWithValue("islimit", is_limit_applicable);
                        cmd.Parameters.AddWithValue("isstock", is_out_of_stock);
                        cmd.Parameters.AddWithValue("id", code);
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
        public IActionResult EditProduct(int id)
        {
            var data = GetProductDetailsbyID(id);
            data.Wait();
            ProductMaster product = data.Result;
            return View(product);
        }

       
    }
}
