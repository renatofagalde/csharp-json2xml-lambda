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
        // No wrapper element: the single top-level JSON key becomes the XML
        // root. {"cliente":{...}} -> <cliente>...</cliente> (direct translate).
        // XML needs exactly one root, so the JSON must have a single top-level
        // key whose value is an object; otherwise DeserializeXmlNode throws.
        XmlDocument? doc = JsonConvert.DeserializeXmlNode(json);

        if (doc?.DocumentElement is null)
            return Results.BadRequest("JSON não produziu um elemento XML raiz.");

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
        // Also covers "root object has multiple properties": XML has no single
        // root for multi-key or top-level-array JSON.
        return Results.BadRequest($"JSON inválido ou sem raiz única: {ex.Message}");
    }
});

app.Run();
