using System.Text.Json;
using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Helper
{
    public sealed class CamelCaseEnumConverter<T>()
    : JsonStringEnumConverter<T>(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
    where T : struct, Enum;
}
