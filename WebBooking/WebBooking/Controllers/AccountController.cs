using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBooking.Abstract;
using WebBooking.Extensions;
using WebBooking.Models.Account;

namespace WebBooking.Controllers;

[Route("api/[controller]/[action]")]
[ApiController]
public class AccountController(IAccountService accountService) : ControllerBase
{
    [HttpPost]
    // Перед виконанням дані автоматично валідує ValidationFilter (FluentValidation)
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        var token = await accountService.LoginAsync(model);
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized("Не вірно вказані дані");
        }
        return Ok(new { Token = token });
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    // Унікальність email, роль (realtor/client) та інші правила перевіряє RegisterModelValidator
    public async Task<IActionResult> Register([FromForm] RegisterModel model)
    {
        try
        {
            var token = await accountService.RegisterAsync(model);
            return Ok(new { Token = token });
        }
        catch (InvalidOperationException ex)
        {
            return GeneralError(ex.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequestModel model)
    {
        var token = await accountService.LoginByGoogleAsync(model.Token);
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized("Не вдалося увійти через Google");
        }
        return Ok(new { Token = token });
    }

    [HttpPost]
    // Відповідь однакова для існуючого й неіснуючого email
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel model)
    {
        var sent = await accountService.ForgotPasswordAsync(model);
        if (!sent)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Не вдалося надіслати лист. Спробуйте пізніше" });
        }
        return Ok(new { message = "Якщо такий email зареєстровано, на нього надіслано лист для відновлення пароля" });
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel model)
    {
        try
        {
            await accountService.ResetPasswordAsync(model);
            return Ok(new { message = "Пароль успішно змінено" });
        }
        catch (InvalidOperationException ex)
        {
            return GeneralError(ex.Message);
        }
    }

    [HttpGet]
    [Authorize]
    // Профіль поточного користувача (id береться з JWT)
    public async Task<IActionResult> Profile()
    {
        var userId = User.GetUserId();
        if (userId is null)
            return Unauthorized();

        var profile = await accountService.GetProfileAsync(userId.Value);
        if (profile is null)
            return NotFound("Користувача не знайдено");

        return Ok(profile);
    }

    // Помилки Identity повертаємо у тому ж форматі, що й ValidationFilter
    private BadRequestObjectResult GeneralError(string message) => BadRequest(new
    {
        status = 400,
        isValid = false,
        errors = new { general = new[] { message } }
    });
}
