using System.Collections.ObjectModel;

namespace BoltNexaCghsBilling.Models;

public class Bill
{
    public int Id { get; set; }
    public string BillNo { get; set; } = string.Empty;
    public DateTime BillDate { get; set; } = DateTime.Now;
    
    // Patient Details
    public string PatientName { get; set; } = string.Empty;
    public string BeneficiaryId { get; set; } = string.Empty;
    public string CardNo { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string Gender { get; set; } = "Male";
    public string DoctorName { get; set; } = string.Empty;

    // Rate Parameters
    public string FacilityType { get; set; } = "nabh";
    public string Tier { get; set; } = "tier_i";
    public string WardType { get; set; } = "general_ward";

    // Amounts
    public decimal TotalAmount { get; set; }
    public decimal Discount { get; set; }
    public decimal NetAmount { get; set; }
    public string PaymentMode { get; set; } = "Cash";
    public string Remarks { get; set; } = string.Empty;

    public ObservableCollection<BillItem> Items { get; set; } = new();
}
