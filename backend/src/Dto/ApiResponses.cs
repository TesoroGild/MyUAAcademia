using System.Text.Json.Serialization;

namespace MyUAAcademiaB.Dto
{
    // Format unique des erreurs : { success: false, code?, message, errors? }.
    // code : seulement quand le front réagit différemment selon le cas (sinon il affiche message).
    // errors : détail par champ ou liste des éléments en cause (ex. étudiants introuvables d'un lot).
    public record ApiError(
        string Message,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Errors = null)
    {
        public bool Success => false;
    }

    // Action réussie sans données à renvoyer : { success: true, message }
    public record ApiDone(string Message)
    {
        public bool Success => true;
    }
}
