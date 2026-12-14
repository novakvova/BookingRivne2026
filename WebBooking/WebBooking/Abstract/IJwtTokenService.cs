using WebBooking.Data.Entities.Identity;

namespace WebBooking.Abstract;

public interface IJwtTokenService
{
    Task<string> CreateTokenAsync(UserEntity user);
}
