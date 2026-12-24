namespace SHIFAA.Models
{
    // Input Model: كلاس بيستقبل البيانات اللي جاية من فورم تسجيل الدخول
    // الـ Model Binding في ASP.NET بيربط كل input في الفورم بالـ property اللي ليها نفس الاسم (name)
    // وعشان كده أسماء الـ properties لازم تطابق الـ name attribute في الـ HTML
    public class LoginInputModel
    {
        // البريد الإلكتروني
        // string? معناها إن القيمة ممكن تبقى null لو الحقل مبعتش، فالأكشن بيتعامل مع الحالة دي
        public string? Email { get; set; }

        // حقل بديل: بنستخدمه لو المستخدم دخل رقم الهاتف بدل البريد
        // الأكشن login بياخد Email أو Identifier، أيهما موجود
        public string? Identifier { get; set; }

        // كلمة المرور اللي المستخدم كتبها، بنعمل لها hash في الأكشن قبل المقارنة بالداتابيز
        public string? Password { get; set; }
    }
}