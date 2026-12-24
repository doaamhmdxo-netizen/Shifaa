namespace SHIFAA.Models
{
    // Input Model: بيستقبل بيانات فورم إنشاء الحساب
    // نفس الفورم بيخدم المريض والدكتور والأدمن، عشان كده فيه حقول خاصة بالدكتور
    // وأسماء الـ properties لازم تطابق الـ name attribute في الـ HTML عشان الـ Model Binding يشتغل
    public class RegisterInputModel
    {
        // نوع الحساب (patient أو doctor)، والأدمن بيتحدد من رابط الدعوة مش من هنا
        public string? AccountRole { get; set; }

        // توكن دعوة الأدمن (لو المستخدم جاي من رابط دعوة)
        public string? InviteToken { get; set; }

        // بيانات أساسية مطلوبة لكل أنواع الحسابات
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Password { get; set; }

        public bool AcceptTerms { get; set; }

        // من هنا لتحت: بيانات خاصة بالدكتور بس، وبتتتجاهل لو الحساب مش دكتور
        public string? Specialty { get; set; }
        public string? LicenseNumber { get; set; }

        // السنين والسعر جايين كـ string عشان الأكشن يحولهم بنفسه
        // بـ TryParse، وبكده لو المستخدم كتب حاجة غلط مفيش Exception
        public string? ExperienceYears { get; set; }
        public string? ConsultationFee { get; set; }

        public string? HospitalName { get; set; }
        public string? ClinicName { get; set; }
        public string? ClinicAddress { get; set; }
        public string? Bio { get; set; }
    }
}