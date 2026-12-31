namespace Rekliq.App.ViewModels;

public sealed record Choice<T>(T Value, string Label)
{
    public override string ToString() => Label;
}

public sealed record VideoSize(int Width, int Height);
