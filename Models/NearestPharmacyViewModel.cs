using SHIFAA.Data;

namespace SHIFAA.Models
{
    /// <summary>
    /// نموذج عرض صفحة الصيدليات القريبة وسجل طلبات الروشتات للمريض.
    /// </summary>
    public class NearestPharmacyViewModel
    {
        public string? UserName { get; set; }
        public string UserPhone { get; set; } = string.Empty;
        public bool IsLoggedInPatient { get; set; }
        public List<PharmacyOrderRecord> PharmacyOrders { get; set; } = new();
    }
}
