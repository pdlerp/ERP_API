namespace ERP_API.Models;

public sealed class BTLExportSummary
{
    public List<BTLUnit> Units { get; set; } = new();
    public List<BTLExportRow> Rows { get; set; } = new();
}

public sealed class BTLUnit
{
    public int UnitID { get; set; }
    public string UnitName { get; set; } = "";
}

public sealed class BTLExportRow
{
    public int MonthNo { get; set; }
    public int? ZoneID { get; set; }
    public string ZoneName { get; set; } = "";
    public int RecordCount { get; set; }
    public decimal TotalValue { get; set; }
    public decimal QtyKg { get; set; }
}
