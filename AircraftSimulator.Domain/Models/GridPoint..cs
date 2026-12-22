using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public readonly record struct GridPoint(int Column, int Row)
{

    public double DistanceInCellsTo(GridPoint other)
    {
        int deltaColumn = Column - other.Column;
        int deltaRow = Row - other.Row;
        return Math.Sqrt((deltaColumn * deltaColumn) + (deltaRow * deltaRow));
    }
}