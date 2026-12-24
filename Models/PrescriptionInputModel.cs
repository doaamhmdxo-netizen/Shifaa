namespace SHIFAA.Models
{
    // Input Model: بيستقبل بيانات فورم إصدار الروشتة اللي الدكتور بيملاه من الداشبورد
    // أسماء الـ properties لازم تطابق الـ name attribute في الـ HTML عشان الـ Model Binding يشتغل
    public class PrescriptionInputModel
    {
        // رقم حساب المريض المختار من القائمة (الأدق)
        public int? PatientUserId { get; set; }

        // اسم المريض اللي الروشتة بتتكتب له
        public string? PatientName { get; set; }

        // تفاصيل الروشتة (الأدوية والجرعات)
        public string? Details { get; set; }

        // اسم الدكتور مش موجود هنا عن قصد:
        // الأكشن بياخده من الـ Session، فمحدش يقدر يصدر روشتة باسم دكتور تاني
    }
}