using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace BoltNexaCghsBilling.Models;

public class BillItem : INotifyPropertyChanged
{
    private int _quantity = 1;
    private decimal _unitRate;
    private decimal _totalAmount;

    public int Id { get; set; }
    public int BillId { get; set; }
    public string CghsCode { get; set; } = string.Empty;
    public string ProcedureName { get; set; } = string.Empty;
    public string Speciality { get; set; } = string.Empty;

    public decimal UnitRate
    {
        get => _unitRate;
        set
        {
            if (_unitRate != value)
            {
                _unitRate = value;
                CalculateTotal();
                OnPropertyChanged();
            }
        }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (_quantity != value)
            {
                _quantity = Math.Max(1, value);
                CalculateTotal();
                OnPropertyChanged();
            }
        }
    }

    public decimal TotalAmount
    {
        get => _totalAmount;
        set
        {
            if (_totalAmount != value)
            {
                _totalAmount = value;
                OnPropertyChanged();
            }
        }
    }

    private void CalculateTotal()
    {
        TotalAmount = UnitRate * Quantity;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
