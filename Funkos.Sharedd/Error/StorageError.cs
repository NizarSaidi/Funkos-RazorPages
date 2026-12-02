using Funkos.Errors;

namespace Funkos.Sharedd.Error;

public class StorageError
{
    public static ValidationError BadRequest(string message) => ValidationError.Create(message);

}