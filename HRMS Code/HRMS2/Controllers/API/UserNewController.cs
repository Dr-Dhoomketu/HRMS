using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserNewController : Controller
    {
        private readonly HRMSDbContext _context;

        public UserNewController(HRMSDbContext context)
        {
            _context = context;
        }

        // LOGIN API
        [HttpPost("Login")]
        public async Task<IActionResult> Login(string username, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Username == username
                                       && x.Password == password
                                       && x.IsActive == true);

            if (user == null)
            {
                return Ok(new
                {
                    Status = false,
                    Message = "Invalid Username or Password"
                });
            }

            return Ok(new
            {
                Status = true,
                Message = "Login Successful",
                Data = new
                {
                    user.Id,
                    user.UserID,
                    user.Name,
                    user.Username,
                    user.RoleId,
                    user.RoleName,
                    user.CompanyId,
                    user.Locationid
                }
            });
        }

        // FORGOT PASSWORD API

        [HttpPost("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword(string username, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                return Ok(new
                {
                    Status = false,
                    Message = "New Password and Confirm Password do not match"
                });
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Username == username);

            if (user == null)
            {
                return Ok(new
                {
                    Status = false,
                    Message = "User not found"
                });
            }

            user.Password = newPassword;
            user.ModifiedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Status = true,
                Message = "Password updated successfully"
            });
        }


        [HttpGet("UserList")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var users = await _context.Users
                    .Select(u => new
                    {
                        u.Id,
                        u.UserID,
                        u.Name,
                        u.Username,
                        u.Password,
                        u.RoleId,
                        u.RoleName,
                        u.Department,
                        u.Email,
                        u.MobileNumber,
                        u.CompanyId,
                        u.Locationid,
                        u.IsActive,
                        u.CreatedDate
                    })
                    .ToListAsync();

                return Ok(new
                {
                    Status = true,
                    Message = "User list fetched successfully",
                    Count = users.Count,
                    Data = users
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = false,
                    Message = ex.Message
                });
            }
        }
    }
}