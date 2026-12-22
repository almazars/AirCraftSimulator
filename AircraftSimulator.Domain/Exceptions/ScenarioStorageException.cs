using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Exceptions;

public sealed class ScenarioStorageException : Exception
{
    public ScenarioStorageException(string message)
        : base(message)
    {
    }

    public ScenarioStorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}