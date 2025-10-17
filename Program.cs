using System.Net;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

string database = "database.txt";
if (!File.Exists(database))
{
    File.WriteAllText(database, "");
}

var sessions = new Dictionary<string, string>();

string? GetUsernameFromRequest(HttpRequest req)
{
    if (req.Cookies.TryGetValue("session", out var token) && sessions.ContainsKey(token))
        return sessions[token];
    return null;
}

app.MapGet("/", (HttpRequest req) =>
{
    string? username = GetUsernameFromRequest(req);
    if (username != null)
    {
        return Results.Text(
            $"<h1>welcome, {username}!</h1>" +
            "<a href='/logout'>Logout</a>",
            "text/html");
    }

    return Results.Text(
        "<h1>main page</h1>" +
        "<a href='/register'>Register</a> | <a href='/login'>Login</a>",
        "text/html");
});

app.MapGet("/register", () =>
{
    return Results.Text(@"
    <h1>Register</h1>
    <form method='post' action='/register'>
      <input name='username' placeholder='Username'><br>
      <input name='password' type='password' placeholder='Password'><br>
      <button type='submit'>Register</button>
    </form>", "text/html");
});

app.MapGet("/login", () =>
{
    return Results.Text(@"
    <h1>Login</h1>
    <form method='post' action='/login'>
      <input name='username' placeholder='Username'><br>
      <input name='password' type='password' placeholder='Password'><br>
      <button type='submit'>Login</button>
    </form>", "text/html");
});

app.MapPost("/register", async (HttpRequest req) =>
{
    var form = await req.ReadFormAsync();
    string user = form["username"];
    string pass = form["password"];

    if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        return Results.Text("Missing username or password.", "text/html");

    var lines = File.ReadAllLines(database);
    if (lines.Any(l => l.Split(':')[0] == user))
        return Results.Text("Username already exists.", "text/html");

    await File.AppendAllTextAsync(database, $"{user}:{pass}\n");
    return Results.Text("Registered! <a href='/login'>Login</a>", "text/html");
});

app.MapPost("/login", async (HttpRequest req, HttpResponse res) =>
{
    var form = await req.ReadFormAsync();
    string user = form["username"];
    string pass = form["password"];

    var line = File.ReadLines(database).FirstOrDefault(l => l.Split(':')[0] == user);
    if (line == null)
        return Results.Text("User not found.", "text/html");

    string db_pass = line.Split(':')[1];
    bool ok = db_pass == pass;
    if (!ok)
        return Results.Text("Invalid password.", "text/html");

    var token = Guid.NewGuid().ToString();
    sessions[token] = user;

    res.Cookies.Append("session", token, new CookieOptions
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Expires = DateTimeOffset.Now.AddHours(1)
    });

    return Results.Text($"Login successful! Welcome, {user}. <a href='/'>main page</a>", "text/html");
});

app.MapGet("/logout", (HttpRequest req, HttpResponse res) =>
{
    if (req.Cookies.TryGetValue("session", out var token))
    {
        sessions.Remove(token);
        res.Cookies.Delete("session");
    }

    return Results.Text("<h1>Logged out!</h1><a href='/'>main page</a>", "text/html");
});

app.Run();
