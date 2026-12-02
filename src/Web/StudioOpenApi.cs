namespace BaosatPdf;

internal static class StudioOpenApi
{
    public static object Create()
    {
        var paths = new Dictionary<string, object>
        {
            ["/api/operations"] = new { get = Describe("List operations", "Studio") },
            ["/api/health"] = new { get = Describe("Check engine health", "Studio") },
            ["/api/demo"] = new { post = Describe("Generate the sample invoice", "Studio") },
            ["/api/workspace/engine/version"] = new { get = Describe("Read the engine version", "Engine", true) },
            ["/api/workspace/engine/debug"] = new { get = Describe("Read engine diagnostics", "Engine", true) }
        };

        foreach (var operation in Operations.All)
        {
            var properties = operation.Fields.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .ToDictionary(field => field, _ => (object)new { type = "string" });
            var files = new { type = "array", items = new { type = "string", format = "binary" } };
            properties.Add("files", files);
            properties.Add("archives", files);
            var action = Describe(operation.Name, operation.Group, true);
            action["operationId"] = operation.Id;
            action["externalDocs"] = new { url = "https://gotenberg.dev/docs/getting-started/routes" };
            action["parameters"] = new[] { new
            {
                name = "Gotenberg-Output-Filename",
                @in = "header",
                schema = new { type = "string" }
            }};
            action["requestBody"] = new
            {
                required = true,
                content = new Dictionary<string, object>
                {
                    ["multipart/form-data"] = new { schema = new { type = "object", properties, additionalProperties = true } }
                }
            };
            paths.Add("/api/workspace/operations/" + operation.Id, new { post = action });
        }

        return new
        {
            openapi = "3.0.3",
            info = new { title = "BAOSAT PDF Studio", version = "1.0", description =
                "Authorize with your workspace key to try document operations. Use the workspace for additional Gotenberg fields and headers." },
            paths,
            components = new { securitySchemes = new Dictionary<string, object> { ["WorkspaceKey"] = new { type = "apiKey", @in = "header", name = "X-Api-Key" } } }
        };
    }

    private static Dictionary<string, object> Describe(string summary, string tag, bool secured = false)
    {
        var result = new Dictionary<string, object>
        {
            ["summary"] = summary,
            ["tags"] = new[] { tag },
            ["responses"] = new Dictionary<string, object>
            {
                ["200"] = new
                {
                    description = "Engine response",
                    content = new Dictionary<string, object>
                    {
                        ["application/pdf"] = new { schema = new { type = "string", format = "binary" } },
                        ["application/json"] = new { schema = new { } },
                        ["application/octet-stream"] = new { schema = new { type = "string", format = "binary" } }
                    }
                },
                ["204"] = new { description = "Accepted for webhook delivery" },
                ["default"] = new { description = "Request or engine error" }
            }
        };
        if (secured)
            result["security"] = new[] { new Dictionary<string, string[]> { ["WorkspaceKey"] = [] } };

        return result;
    }
}
