namespace BoltNexaCghsBilling.Models;

public class CghsItem
{
    public int Id { get; set; }
    public string CghsCode { get; set; } = string.Empty;
    public string ProcedureName { get; set; } = string.Empty;
    public string Speciality { get; set; } = string.Empty;
    public int SNo { get; set; }
    public decimal Rate { get; set; }

    public string DisplayText => $"[{CghsCode}] {ProcedureName} — ₹{Rate:N2}";
}
