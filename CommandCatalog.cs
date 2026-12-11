namespace _18._11._26_client_CrossPlatform;

/// <summary>Описание одной команды для меню справки.</summary>
public sealed record CommandInfo(string Syntax, string Description);

/// <summary>Локальный справочник команд протокола — чтобы не выводить их в общий чат.</summary>
public static class CommandCatalog
{
    public static IReadOnlyList<CommandInfo> Common { get; } =
    [
        new CommandInfo("/help", "Открыть эту справку"),
        new CommandInfo("/users", "Кто сейчас онлайн"),
        new CommandInfo("/whoami", "Ваш логин и роль"),
        new CommandInfo("/channels", "Список каналов команды"),
        new CommandInfo("/join <канал>", "Перейти в другой канал"),
        new CommandInfo("/profile [логин]", "Профиль участника (без логина — свой)"),
        new CommandInfo("/profile update <json>", "Сохранить профиль (используется конструктором)"),
        new CommandInfo("/register <логин> <пароль>", "Создать аккаунт (до входа)"),
        new CommandInfo("/login <логин> <пароль>", "Войти в аккаунт"),
        new CommandInfo("/passwd <старый> <новый>", "Сменить свой пароль"),
        new CommandInfo("/logout", "Выйти из аккаунта")
    ];

    public static IReadOnlyList<CommandInfo> Admin { get; } =
    [
        new CommandInfo("/createchannel <имя> [описание]", "Создать канал команды"),
        new CommandInfo("/editchannel <канал> <описание>", "Изменить описание канала"),
        new CommandInfo("/renamechannel <старый> <новый>", "Переименовать канал"),
        new CommandInfo("/deletechannel <канал>", "Удалить канал (кроме «общий»)"),
        new CommandInfo("/useradd <логин> <пароль> <Admin|User>", "Создать пользователя (алиас: /adduser)"),
        new CommandInfo("/userdel <логин>", "Удалить пользователя (алиас: /deluser)"),
        new CommandInfo("/setrole <логин> <Admin|User>", "Изменить роль пользователя"),
        new CommandInfo("/userlist", "Все пользователи из БД сервера (алиас: /dbusers)")
    ];
}
