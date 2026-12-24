namespace SHIFAA.Models
{
    // Input Model: بيستقبل بيانات فورم حجز الموعد من صفحة book_appointment
    // أسماء الـ properties لازم تطابق الـ name attribute في الـ HTML عشان الـ Model Binding يشتغل
    public class BookingInputModel
    {
        // رقم الدكتور اللي المريض اختاره
        // int مش nullable، فلو مبعتش قيمة هتبقى 0
        public int DoctorId { get; set; }

        // اسم الدكتور، والأكشن بيحط اسم افتراضي لو القيمة فاضية
        public string? DoctorName { get; set; }

        // التاريخ والوقت جايين كـ string منفصلين من الفورم
        // والأكشن بيدمجهم في نص واحد قبل الحفظ في الداتابيز
        public string? AppointmentDate { get; set; }
        public string? AppointmentTime { get; set; }

        // نوع الزيارة (استشارة أونلاين أو في العيادة)
        public string? VisitType { get; set; }

        // بيانات المريض
        public string? PatientName { get; set; }
        public string? PhoneNumber { get; set; }

        // ملاحظات اختيارية من المريض
        public string? Notes { get; set; }
    }
}