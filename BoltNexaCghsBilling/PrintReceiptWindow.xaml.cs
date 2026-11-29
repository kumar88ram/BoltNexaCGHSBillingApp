using System.Windows;
using System.Windows.Controls;
using BoltNexaCghsBilling.Models;
using BoltNexaCghsBilling.Services;

namespace BoltNexaCghsBilling;

public partial class PrintReceiptWindow : Window
{
    private readonly Bill _bill;
    private readonly DatabaseService _dbService;

    public PrintReceiptWindow(Bill bill, DatabaseService dbService)
    {
        InitializeComponent();
        _bill = bill;
        _dbService = dbService;
        LoadBillData();
    }

    private void LoadBillData()
    {
        var settings = _dbService.GetSettings();
        if (settings.TryGetValue("hospital_name", out var hName)) TxtHospName.Text = hName;
        if (settings.TryGetValue("hospital_address", out var hAddr)) TxtHospAddress.Text = hAddr;
        if (settings.TryGetValue("cghs_code", out var cCode) && settings.TryGetValue("contact_number", out var contact))
        {
            TxtHospCode.Text = $"CGHS Code: {cCode} | Contact: {contact}";
        }
        if (settings.TryGetValue("receipt_footer", out var footer)) TxtFooterMsg.Text = footer;

        TxtBadgeFacility.Text = _bill.FacilityType.ToUpper() == "NABH" ? "CGHS NABH RATES" : "CGHS NON-NABH RATES";
        TxtPatient.Text = $"Patient: {_bill.PatientName} ({(_bill.Age.HasValue ? _bill.Age + " Y" : "")} / {_bill.Gender})";
        TxtBenId.Text = $"Beneficiary ID: {_bill.BeneficiaryId}";
        TxtCard.Text = $"CGHS Card No: {_bill.CardNo}";
        TxtDoctor.Text = $"Doctor: {_bill.DoctorName}";

        TxtBillNo.Text = $"Bill No: {_bill.BillNo}";
        TxtBillDate.Text = $"Date: {_bill.BillDate:dd-MMM-yyyy HH:mm}";
        TxtCategory.Text = $"Pricing: {_bill.Tier.Replace('_', ' ').ToUpper()} | {_bill.WardType.Replace('_', ' ').ToUpper()}";
        TxtPayment.Text = $"Payment Mode: {_bill.PaymentMode}";

        IcItems.ItemsSource = _bill.Items;

        TxtGross.Text = $"₹{_bill.TotalAmount:N2}";
        TxtDisc.Text = $"₹{_bill.Discount:N2}";
        TxtNet.Text = $"₹{_bill.NetAmount:N2}";
    }

    private void BtnPrint_Click(object sender, RoutedEventArgs e)
    {
        PrintDialog printDlg = new();
        if (printDlg.ShowDialog() == true)
        {
            printDlg.PrintVisual(PrintArea, $"CGHS_Bill_{_bill.BillNo}");
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
