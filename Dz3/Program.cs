using Humanizer;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IUserRepository, UseUsers>();
var app = builder.Build();

#region
//app.MapGet("/", async (context) =>
//{
//    var repo = context.RequestServices.GetRequiredService<IUserRepository>();
//    context.Response.ContentType = "text/html";
//    var html = "<h1>Users</h1><a href='/add'>Add user</a><ul>";
//    var users = repo.GetAll();

//    if (users != null)
//    {
//        foreach (var u in users)
//            html += $"<li>{u.Id}: {u.Name} ({u.Age}) " +
//                    $"<a href='/edit/{u.Id}'>Edit</a> " +
//                    $"<a href='/delete/{u.Id}'>Delete</a></li>";
//    }

//    html += "</ul>";
//    await context.Response.WriteAsync(html);
//});

//app.MapGet("/add", async (context) =>
//{
//    context.Response.ContentType = "text/html; charset=utf-8";

//    await context.Response.WriteAsync("""
//        <!DOCTYPE html>
//        <html lang="ru">
//        <head>
//            <meta charset="UTF-8">
//            <title>Add user</title>
//        </head>
//        <body>
//            <h1>Add user</h1>

//            <form method="post" action="/add">
//                <label>
//                    Имя:
//                    <input type="text" name="name" required>
//                </label>
//                <br><br>

//                <label>
//                    Возраст:
//                    <input type="number" name="age" min="0" required>
//                </label>
//                <br><br>

//                <button type="submit">Сохранить</button>
//            </form>

//            <br>
//            <a href="/">Назад</a>
//        </body>
//        </html>
//    """);
//});

//app.MapPost("/add", async (context) =>
//{
//    var form = context.Request.Form;
//    var repo = context.RequestServices.GetRequiredService<IUserRepository>();

//    string name = form["name"];
//    int age = 0;
//    Int32.TryParse(form["age"], out age);

//    if (name != null && age != null)
//    {
//        repo.Add(new User(0, name, age));
//    }
//    else 
//    {
//        context.Response.Redirect("/add");
//    }
//    context.Response.Redirect("/");
//});

//app.MapGet("/edit/{id:int}", async (int id, HttpContext context) =>
//{
//    context.Response.ContentType = "text/html; charset=utf-8";
//    var repo = context.RequestServices.GetRequiredService<IUserRepository>();

//    User user = repo.GetById(id);

//    await context.Response.WriteAsync($"""
//        <!DOCTYPE html>
//        <html lang="ru">
//        <head>
//            <meta charset="UTF-8">
//            <title>Edit user</title>
//        </head>
//        <body>
//            <h1>Редактировать пользователя</h1>

//            <form method="post" action="/edit">
//                <input type="hidden" name="id" value="{user.Id}">

//                <label>
//                    Имя:
//                    <input type="text" name="name" value="{user.Name}" required>
//                </label>
//                <br><br>

//                <label>
//                    Возраст:
//                    <input type="number" name="age" value="{user.Age}" min="0" required>
//                </label>
//                <br><br>

//                <button type="submit">Сохранить</button>
//            </form>

//            <br>
//            <a href="/">Назад</a>
//        </body>
//        </html>
//    """);
//});

//app.MapPost("/edit", async (HttpContext context) =>
//{
//    var repo = context.RequestServices.GetRequiredService<IUserRepository>();
//    var form = await context.Request.ReadFormAsync();

//    if (!int.TryParse(form["id"], out var id) || !int.TryParse(form["age"], out var age))
//    {
//        context.Response.StatusCode = 400;
//        await context.Response.WriteAsync("Invalid data");
//        return;
//    }

//    repo.Update(new User(id, form["name"], age));
//    context.Response.Redirect("/");
//});

//app.MapGet("/delete/{id:int}", async (int id, HttpContext context) =>
//{
//    var repo = context.RequestServices.GetRequiredService<IUserRepository>();
//    repo.Delete(id);
//    context.Response.Redirect("/");
//});
#endregion

app.Use(async (context, next) =>
{
    if (context.Request.Query.TryGetValue("value", out var valueStr) && int.TryParse(valueStr, out var value) && value < 1_000_000)
    {
        await next();
        return;
    }

    context.Response.StatusCode = StatusCodes.Status400BadRequest;
    await context.Response.WriteAsync("Invalid or missing value");
});

app.UseMiddleware<NumberDeterminantMiddleware>();

app.Run();

interface IUserRepository
{
    List<User> GetAll();
    User GetById(int id);
    void Add(User user);
    void Update(User user);
    void Delete(int id);
}


class UseUsers : IUserRepository
{
    private List<User> users = new();
    private int nextId = 0;

    public List<User> GetAll() => users;
    public User GetById(int id) 
    {
        User us = users.FirstOrDefault(u => u.Id == id);
        if (us == null)
            throw new Exception("Not found");
        return us;
    }

    public void Add(User user) 
    {
        user.Id = nextId++;
        users.Add(user);
    }

    public void Delete(int id) 
    {
        users.Remove(GetById(id));
    }

    public void Update(User user) 
    {
        var existing = GetById(user.Id);
        users.Remove(existing);

        existing.Name = user.Name;
        existing.Age = user.Age;
        users.Add(existing);
    }
}


public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int Age { get; set; }

    public User(int id, string name, int age)
    {
        Id = id;
        Name = name;
        Age = age;
    }
}

public class NumberDeterminantMiddleware
{
    readonly RequestDelegate next;
    public NumberDeterminantMiddleware(RequestDelegate next)
    {
        this.next = next;
    }
    public async Task InvokeAsync(HttpContext context)
    {
        if (int.TryParse(context.Request.Query["value"], out int result))
        {
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(result.ToWords());
        }
        else
        {
            await next.Invoke(context);
        }
    }
}