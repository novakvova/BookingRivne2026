namespace WebBooking.Security;

public static class Roles
{
    public const string Admin = "admin";
    public const string Realtor = "realtor";
    public const string Client = "client";

    public static List<string> ListRoles() => [Admin, Realtor, Client];

    /// <summary>Ролі, які користувач може обрати сам при реєстрації (за ТЗ: Ріелтор або Клієнт).</summary>
    public static List<string> RegisterRoles() => [Realtor, Client];
}
