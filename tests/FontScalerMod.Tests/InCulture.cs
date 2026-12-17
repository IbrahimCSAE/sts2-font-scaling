using System;
using System.Globalization;

namespace FontScalerMod.Tests;

/// <summary>Switches the current thread to another culture until disposed.</summary>
internal sealed class InCulture : IDisposable
{
    private readonly CultureInfo _previous = CultureInfo.CurrentCulture;

    public InCulture(string name) => CultureInfo.CurrentCulture = new CultureInfo(name);

    public void Dispose() => CultureInfo.CurrentCulture = _previous;
}
