using Riok.Mapperly.Abstractions;
using WebBooking.Data.Entities.Identity;
using WebBooking.Models.Account;

namespace WebBooking.Mappers;

/// <summary>
/// Маппінг акаунта між моделями та сутністю UserEntity (код генерує Mapperly).
/// Пароль, зображення та ролі обробляються в сервісах окремо.
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Source)]
public partial class AccountMapper
{
    [MapProperty(nameof(RegisterModel.Email), nameof(UserEntity.UserName))]
    [MapperIgnoreSource(nameof(RegisterModel.Password))]
    [MapperIgnoreSource(nameof(RegisterModel.ConfirmPassword))]
    [MapperIgnoreSource(nameof(RegisterModel.ImageFile))]
    [MapperIgnoreSource(nameof(RegisterModel.Role))]
    public partial UserEntity ToUserEntity(RegisterModel model);

    [MapProperty(nameof(GoogleAccountModel.Email), nameof(UserEntity.UserName))]
    [MapperIgnoreSource(nameof(GoogleAccountModel.GoogleId))]
    [MapperIgnoreSource(nameof(GoogleAccountModel.Picture))]
    public partial UserEntity ToUserEntity(GoogleAccountModel model);

    // У сутності багато полів Identity, тому тут обов'язкові всі поля ПРИЗНАЧЕННЯ.
    // Ролі завантажуються через UserManager і заповнюються в сервісі.
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    [MapperIgnoreTarget(nameof(ProfileModel.Roles))]
    public partial ProfileModel ToProfileModel(UserEntity user);
}
