using System.Text;
using System.Xml;
using Amazon.Lambda.AspNetCoreServer.Hosting;
using Newtonsoft.Json;

var builder = WebApplication.CreateBuilder(args);

// Runs this same minimal API as a Lambda. HttpApi == payload format v2.0,
// which is also what Lambda Function URLs send, so this source fits both.
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);

var app = builder.Build();

// Map() with no HTTP-method constraint matches EVERY verb (GET/POST/PUT/...).
app.Map("/any-groselhas", async (HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body, Encoding.UTF8);
    var json = await reader.ReadToEndAsync();

    if (string.IsNullOrWhiteSpace(json))
        return Results.BadRequest("Corpo da requisição vazio.");

    try
    {
        // "root" guarantees the single root element that XML requires.
        XmlDocument? doc = JsonConvert.DeserializeXmlNode(json, "root");

        var settings = new XmlWriterSettings
        {
            Indent = true,
            OmitXmlDeclaration = false,
            // UTF-8 without BOM -> declaration reads encoding="utf-8".
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };

        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, settings))
        {
            doc!.Save(writer);
        }

        var xml = Encoding.UTF8.GetString(stream.ToArray());
        return Results.Content(xml, "application/xml");
    }
    catch (JsonException ex)
    {
        return Results.BadRequest($"JSON inválido: {ex.Message}");
    }
});

app.Run();
