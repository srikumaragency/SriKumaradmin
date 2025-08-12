using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using SKumaradmin.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SKumaradmin.Controllers
{
    public class LoginController : Controller
    {
        private readonly IConfiguration _configuration;

        public LoginController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Authenticate([FromBody] LoginModel loginModel)
        { 
            bool isvaliduser= ValidateUser(loginModel.username, loginModel.password);
           // if (loginModel.username == "user" && loginModel.password == "password")
           if (isvaliduser)
          {
               
                var token = GenerateJwtToken(loginModel.username);
                HttpContext.Session.SetString("jwt_token", token);

                // Retrieve a value from the session
                
                return Ok(new { Token = token, RedirectUrl = "/Estimate/Index" });
               
            }
            return Ok(new { Token = "", RedirectUrl = "" });
        }

        
        private string GenerateJwtToken(string username)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                _configuration["Jwt:Issuer"],
                _configuration["Jwt:Audience"],
                claims,
                expires: DateTime.Now.AddMinutes(30),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
        public IActionResult AccessDenied()
        {
            return View();
        }
        public IActionResult Logout()
        {
            // Clear the session
            HttpContext.Session.SetString("jwt_token", "");
            // Optionally, you might also want to redirect the user to a login page or home page
            return RedirectToAction("Index");
        }
        public bool ValidateUser(string username, string password)
        {
            // Hardcoded admin credentials for local testing
            if (username == "support@srikumar.com" && password == "srimathi123#")
            {
                return true;
            }

            try
            {
                var connString = _configuration.GetConnectionString("DefaultConnection");
                using var connection = new NpgsqlConnection(connString);
                connection.Open();

                using var command = new NpgsqlCommand("SELECT Password FROM System_user WHERE Username = @username", connection);
                command.Parameters.AddWithValue("username", username);

                // Execute the command and read the result
                var storedPassword = command.ExecuteScalar() as string;

                if (storedPassword == null)
                {
                    return false; // User does not exist
                }

                // Compare the provided password with the stored plaintext password
                return storedPassword == password;
            }
            catch (Exception ex)
            {
                // If database connection fails, fall back to hardcoded credentials
                Console.WriteLine($"Database connection failed: {ex.Message}");
                return false;
            }
        }
    }
}
