namespace Juggernaut;

public class JuggernautException : Exception
{
    public JuggernautException() { }

    public JuggernautException(string errorMessage) : base(errorMessage) { }
}
