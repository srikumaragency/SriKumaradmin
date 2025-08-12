using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SKumaradmin.Utility
{
    public class JwtAuthorizationFilter : IAuthorizationFilter
    {
        

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var path = context.HttpContext.Request.Path.Value;
            if (path != null && (path.StartsWith("/Login/Authenticate", StringComparison.OrdinalIgnoreCase)|| path.StartsWith("/Login/Logout", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/Login/AccessDenied", StringComparison.OrdinalIgnoreCase) ||
                                 path=="/"))
            {
                return; // Allow access to these pages without authorization
            }
            var request = context.HttpContext.Request;
            if (request!=null)
            {

                var token = context.HttpContext.Session.GetString("jwt_token");
                if (token != "")
                {


                    var principal = ValidateToken(token);

                    if (principal != null)
                    {
                        // Set HttpContext.User to the validated principal
                        context.HttpContext.User = principal;
                        return; // User is authorized
                    }
                }
                else
                {
                    context.Result = new RedirectToActionResult("Logout", "Login", null);
                }
            }
            context.Result = new RedirectToActionResult("Logout", "Login", null);
        }

        private ClaimsPrincipal ValidateToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes("dGhpcyBpcyBhIHZlcnkgbG9uZyBzZWNyZXQga2V5IHdpdGggdGhlIHByb3BlciBzaXpl");
            try
            {
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = "test.com",
                    ValidAudience = "test.com",
                    IssuerSigningKey = new SymmetricSecurityKey(key)
                };

                // Validate token and return the principal
                var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
                return principal;
            }
            catch
            {
                // Token validation failed
                return null;
            }
           
        }
        }
    }
