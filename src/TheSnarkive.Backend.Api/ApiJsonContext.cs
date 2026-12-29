using System.Text.Json;
using System.Text.Json.Serialization;

using TheSnarkive.Backend.Api.Features.ExampleItems;

namespace TheSnarkive.Backend.Api;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(CreateExampleItemRequest))]
[JsonSerializable(typeof(ExampleItemResponse))]
[JsonSerializable(typeof(ExampleItemValidationError))]
internal sealed partial class ApiJsonContext : JsonSerializerContext;