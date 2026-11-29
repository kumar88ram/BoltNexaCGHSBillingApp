using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BoltNexaCghsBilling.Models;
using BoltNexaCghsBilling.Services;

namespace BoltNexaCghsBilling;

public partial class MainWindow : Window
{
    private readonly DatabaseService _dbService;
    private readonly ObservableCollection<BillItem> _billItems = new();
    private CghsItem? _selectedSearchItem;
    private string _activeFacility = "nabh";
    private string _activeTier = "tier_i";
    private string _activeWard = "general_ward";
    private bool _isInitialized = false;

    public MainWindow()
    {
        App.Log("MainWindow.ctor started");
        _dbService = new DatabaseService();
        App.Log("MainWindow.DatabaseService initialized");

        InitializeComponent();
        App.Log("MainWindow.InitializeComponent done");

        DgBillItems.ItemsSource = _billItems;
        _isInitialized = true;

        LoadHospitalSettings();
        App.Log("MainWindow.LoadHospitalSettings done");
        ResetBillForm();
        App.Log("MainWindow.ResetBillForm done");
        LoadRateMaster();
        App.Log("MainWindow.LoadRateMaster done");
        UpdateStatusIndicator();

        this.Loaded += (s, e) => App.Log("MainWindow.Loaded fired");
        this.Closing += (s, e) => App.Log($"MainWindow.Closing fired, cancel={e.Cancel}");
        this.Closed += (s, e) => App.Log("MainWindow.Closed fired");
    }

    private void LoadHospitalSettings()
    {
        var settings = _dbService.GetSettings();
        if (settings.TryGetValue("hospital_name", out var hName) &&
            settings.TryGetValue("cghs_code", out var cCode))
        {
            if (TxtHospitalSubtitle != null)
                TxtHospitalSubtitle.Text = $"{hName} | Empanelled CGHS No: {cCode}";
            if (TxtSetHospitalName != null) TxtSetHospitalName.Text = hName;
            if (TxtSetCghsCode != null) TxtSetCghsCode.Text = cCode;
        }
        if (settings.TryGetValue("hospital_address", out var addr) && TxtSetAddress != null) 
            TxtSetAddress.Text = addr;
        if (settings.TryGetValue("contact_number", out var contact) && TxtSetContact != null) 
            TxtSetContact.Text = contact;
        if (settings.TryGetValue("receipt_footer", out var footer) && TxtSetFooter != null) 
            TxtSetFooter.Text = footer;
    }

    private void ResetBillForm()
    {
        if (!_isInitialized) return;
        TxtBillNoDisplay.Text = _dbService.GenerateNextBillNo();
        TxtPatientName.Clear();
        TxtBeneficiaryId.Clear();
        TxtCardNo.Clear();
        TxtMobile.Clear();
        TxtAge.Clear();
        CmbGender.SelectedIndex = 0;
        TxtDoctor.Clear();
        TxtRemarks.Clear();
        TxtDiscount.Text = "0";

        _billItems.Clear();
        ClearItemInput();
        RecalculateTotals();
        TxtPatientName.Focus();
    }

    private void ClearItemInput()
    {
        if (!_isInitialized) return;
        TxtSearchItem.Clear();
        _selectedSearchItem = null;
        TxtQty.Text = "1";
        TxtSelectedRatePreview.Text = "₹0.00";
        if (SearchPopup != null) SearchPopup.IsOpen = false;
    }

    #region Navigation
    private void NavBilling_Click(object sender, RoutedEventArgs e) => SwitchTab(0);
    private void NavHistory_Click(object sender, RoutedEventArgs e)
    {
        SwitchTab(1);
        LoadBillHistory();
    }
    private void NavRates_Click(object sender, RoutedEventArgs e)
    {
        SwitchTab(2);
        LoadRateMaster();
    }
    private void NavSettings_Click(object sender, RoutedEventArgs e) => SwitchTab(3);
    private void NavAbout_Click(object sender, RoutedEventArgs e) => SwitchTab(4);

    private void BtnVisitWebsite_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "https://boltnexa.com",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not open website: {ex.Message}", "Browser", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void SwitchTab(int index)
    {
        MainTabs.SelectedIndex = index;
        BtnNavBilling.Style = (Style)FindResource(index == 0 ? "PrimaryButton" : "SecondaryButton");
        BtnNavHistory.Style = (Style)FindResource(index == 1 ? "PrimaryButton" : "SecondaryButton");
        BtnNavRates.Style = (Style)FindResource(index == 2 ? "PrimaryButton" : "SecondaryButton");
        BtnNavSettings.Style = (Style)FindResource(index == 3 ? "PrimaryButton" : "SecondaryButton");
        if (BtnNavAbout != null)
            BtnNavAbout.Style = (Style)FindResource(index == 4 ? "PrimaryButton" : "SecondaryButton");
    }
    #endregion

    #region Rate & Facility Selection (Core Audio Requirement)
    private void Facility_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized) return;
        _activeFacility = (RbNabh?.IsChecked == true) ? "nabh" : "non_nabh";
        UpdateStatusIndicator();
        AutoUpdateCurrentItemRates();
    }

    private void RateParam_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        if (CmbTier?.SelectedItem is ComboBoxItem tierItem && tierItem.Tag != null)
        {
            _activeTier = tierItem.Tag.ToString()!;
        }
        if (CmbWard?.SelectedItem is ComboBoxItem wardItem && wardItem.Tag != null)
        {
            _activeWard = wardItem.Tag.ToString()!;
        }
        UpdateStatusIndicator();
        AutoUpdateCurrentItemRates();
    }

    private void UpdateStatusIndicator()
    {
        if (TxtStatus == null) return;
        string facName = _activeFacility == "nabh" ? "NABH" : "NON-NABH";
        string tierName = _activeTier.Replace('_', ' ').ToUpper();
        string wardName = _activeWard.Replace('_', ' ').ToUpper();
        TxtStatus.Text = $"Active Pricing Mode: {facName} | {tierName} | {wardName}";
    }

    private void AutoUpdateCurrentItemRates()
    {
        if (!_isInitialized || _billItems.Count == 0) return;

        foreach (var item in _billItems)
        {
            decimal newRate = _dbService.GetRate(item.CghsCode, _activeTier, _activeFacility, _activeWard);
            item.UnitRate = newRate;
        }
        RecalculateTotals();
    }

    private void BtnRecalculate_Click(object sender, RoutedEventArgs e)
    {
        AutoUpdateCurrentItemRates();
        MessageBox.Show($"Recalculated {_billItems.Count} items with {_activeFacility.ToUpper()} rates.", 
                        "Rates Updated", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    #endregion

    #region Fast Search & Item Addition
    private void TxtSearchItem_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized || TxtSearchItem == null) return;
        string q = TxtSearchItem.Text.Trim();
        if (q.Length < 2)
        {
            if (SearchPopup != null) SearchPopup.IsOpen = false;
            return;
        }

        var results = _dbService.SearchItems(q, _activeTier, _activeFacility, _activeWard, 40);
        if (results.Count > 0)
        {
            LstSearchResults.ItemsSource = results;
            SearchPopup.IsOpen = true;
        }
        else
        {
            SearchPopup.IsOpen = false;
        }
    }

    private void TxtSearchItem_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && SearchPopup.IsOpen && LstSearchResults.Items.Count > 0)
        {
            LstSearchResults.Focus();
            LstSearchResults.SelectedIndex = 0;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && _selectedSearchItem != null)
        {
            TxtQty.Focus();
            TxtQty.SelectAll();
            e.Handled = true;
        }
    }

    private void LstSearchResults_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && LstSearchResults.SelectedItem is CghsItem item)
        {
            SelectSearchItem(item);
            TxtQty.Focus();
            TxtQty.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            SearchPopup.IsOpen = false;
            TxtSearchItem.Focus();
            e.Handled = true;
        }
    }

    private void LstSearchResults_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LstSearchResults.SelectedItem is CghsItem item)
        {
            SelectSearchItem(item);
            TxtQty.Focus();
            TxtQty.SelectAll();
        }
    }

    private void SelectSearchItem(CghsItem item)
    {
        _selectedSearchItem = item;
        TxtSearchItem.Text = $"[{item.CghsCode}] {item.ProcedureName}";
        TxtSelectedRatePreview.Text = $"₹{item.Rate:N2}";
        SearchPopup.IsOpen = false;
    }

    private void TxtQty_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            BtnAddItem_Click(sender, e);
            e.Handled = true;
        }
    }

    private void BtnAddItem_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSearchItem == null)
        {
            string q = TxtSearchItem.Text.Trim();
            if (!string.IsNullOrEmpty(q))
            {
                var matches = _dbService.SearchItems(q, _activeTier, _activeFacility, _activeWard, 1);
                if (matches.Count > 0)
                {
                    _selectedSearchItem = matches[0];
                }
            }
        }

        if (_selectedSearchItem == null)
        {
            MessageBox.Show("Please select a valid CGHS investigation or procedure from search.", "No Item Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtSearchItem.Focus();
            return;
        }

        if (!int.TryParse(TxtQty.Text, out int qty) || qty <= 0) qty = 1;

        var existing = _billItems.FirstOrDefault(x => x.CghsCode == _selectedSearchItem.CghsCode);
        if (existing != null)
        {
            existing.Quantity += qty;
        }
        else
        {
            _billItems.Add(new BillItem
            {
                CghsCode = _selectedSearchItem.CghsCode,
                ProcedureName = _selectedSearchItem.ProcedureName,
                Speciality = _selectedSearchItem.Speciality,
                UnitRate = _selectedSearchItem.Rate,
                Quantity = qty
            });
        }

        ClearItemInput();
        RecalculateTotals();
        TxtSearchItem.Focus();
    }

    private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is BillItem item)
        {
            _billItems.Remove(item);
            RecalculateTotals();
        }
    }
    #endregion

    #region Totals & Calculations
    private void RecalculateTotals()
    {
        if (!_isInitialized || TxtTotalItems == null || TxtGrossAmount == null || TxtNetAmount == null) return;
        decimal gross = _billItems.Sum(x => x.TotalAmount);
        decimal.TryParse(TxtDiscount?.Text, out decimal discount);
        if (discount < 0) discount = 0;
        decimal net = Math.Max(0, gross - discount);

        TxtTotalItems.Text = _billItems.Count.ToString();
        TxtGrossAmount.Text = $"₹{gross:N2}";
        TxtNetAmount.Text = $"₹{net:N2}";
    }

    private void TxtDiscount_TextChanged(object sender, TextChangedEventArgs e)
    {
        RecalculateTotals();
    }
    #endregion

    #region Bill Saving & Printing
    private Bill? BuildCurrentBill()
    {
        string pName = TxtPatientName.Text.Trim();
        if (string.IsNullOrWhiteSpace(pName))
        {
            MessageBox.Show("Please enter Patient Name.", "Required Field", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtPatientName.Focus();
            return null;
        }

        if (_billItems.Count == 0)
        {
            MessageBox.Show("Please add at least one investigation or procedure to the bill.", "Empty Bill", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtSearchItem.Focus();
            return null;
        }

        int? age = null;
        if (int.TryParse(TxtAge.Text, out int a)) age = a;

        decimal.TryParse(TxtDiscount.Text, out decimal discount);
        decimal gross = _billItems.Sum(x => x.TotalAmount);
        decimal net = Math.Max(0, gross - discount);

        string pMode = (CmbPaymentMode.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Cash";

        return new Bill
        {
            BillNo = TxtBillNoDisplay.Text,
            BillDate = DateTime.Now,
            PatientName = pName,
            BeneficiaryId = TxtBeneficiaryId.Text.Trim(),
            CardNo = TxtCardNo.Text.Trim(),
            Mobile = TxtMobile.Text.Trim(),
            Age = age,
            Gender = (CmbGender.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Male",
            DoctorName = TxtDoctor.Text.Trim(),
            FacilityType = _activeFacility,
            Tier = _activeTier,
            WardType = _activeWard,
            TotalAmount = gross,
            Discount = discount,
            NetAmount = net,
            PaymentMode = pMode,
            Remarks = TxtRemarks.Text.Trim(),
            Items = new ObservableCollection<BillItem>(_billItems)
        };
    }

    private void BtnSaveOnly_Click(object sender, RoutedEventArgs e)
    {
        var bill = BuildCurrentBill();
        if (bill == null) return;

        try
        {
            _dbService.SaveBill(bill);
            MessageBox.Show($"Bill {bill.BillNo} saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            ResetBillForm();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving bill: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnSaveAndPrint_Click(object sender, RoutedEventArgs e)
    {
        var bill = BuildCurrentBill();
        if (bill == null) return;

        try
        {
            _dbService.SaveBill(bill);
            var printWin = new PrintReceiptWindow(bill, _dbService) { Owner = this };
            printWin.ShowDialog();
            ResetBillForm();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving & printing bill: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnClearForm_Click(object sender, RoutedEventArgs e)
    {
        if (_billItems.Count > 0)
        {
            var res = MessageBox.Show("Clear the current bill form?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;
        }
        ResetBillForm();
    }
    #endregion

    #region Bill History
    private void LoadBillHistory()
    {
        var bills = _dbService.GetRecentBills(100);
        DgBillHistory.ItemsSource = bills;
    }

    private void TxtHistorySearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        string q = TxtHistorySearch.Text.Trim().ToLower();
        var all = _dbService.GetRecentBills(100);
        if (string.IsNullOrEmpty(q))
        {
            DgBillHistory.ItemsSource = all;
        }
        else
        {
            DgBillHistory.ItemsSource = all.Where(b => 
                b.BillNo.ToLower().Contains(q) || 
                b.PatientName.ToLower().Contains(q) || 
                b.BeneficiaryId.ToLower().Contains(q)).ToList();
        }
    }

    private void BtnRefreshHistory_Click(object sender, RoutedEventArgs e) => LoadBillHistory();

    private void BtnReprintHistory_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is Bill summary)
        {
            var fullBill = _dbService.GetBillWithItems(summary.Id);
            if (fullBill != null)
            {
                var printWin = new PrintReceiptWindow(fullBill, _dbService) { Owner = this };
                printWin.ShowDialog();
            }
        }
    }
    #endregion

    #region Rate Master Explorer
    private void LoadRateMaster()
    {
        if (!_isInitialized) return;
        string q = TxtMasterSearch?.Text?.Trim() ?? "";
        var items = _dbService.SearchItems(q, _activeTier, _activeFacility, _activeWard, 100);
        if (DgRateMaster != null)
        {
            DgRateMaster.ItemsSource = items;
        }
    }

    private void TxtMasterSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoadRateMaster();
    }
    #endregion

    #region Settings
    private void BtnSaveSettings_Click(object sender, RoutedEventArgs e)
    {
        _dbService.SaveSetting("hospital_name", TxtSetHospitalName.Text.Trim());
        _dbService.SaveSetting("cghs_code", TxtSetCghsCode.Text.Trim());
        _dbService.SaveSetting("hospital_address", TxtSetAddress.Text.Trim());
        _dbService.SaveSetting("contact_number", TxtSetContact.Text.Trim());
        _dbService.SaveSetting("receipt_footer", TxtSetFooter.Text.Trim());

        LoadHospitalSettings();
        MessageBox.Show("Settings saved successfully!", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    #endregion

    #region Global Keyboard Shortcuts
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1) { NavAbout_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.F2) { NavBilling_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.F3) { NavHistory_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.F4) { NavRates_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.F9) { NavSettings_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.F5 && MainTabs.SelectedIndex == 0) { BtnSaveAndPrint_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && MainTabs.SelectedIndex == 0)
        {
            BtnSaveOnly_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && MainTabs.SelectedIndex == 0 && (SearchPopup == null || !SearchPopup.IsOpen))
        {
            BtnClearForm_Click(sender, e);
            e.Handled = true;
        }
    }
    #endregion
}
