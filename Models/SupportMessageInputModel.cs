namespace SHIFAA.Models
{
    // Input Model: بيستقبل بيانات فورم رسالة الدعم اللي بتتبعت من صفحات كتير في الموقع
    // أسماء الـ properties لازم تطابق الـ name attribute في الـ HTML عشان الـ Model Binding يشتغل
    public class SupportMessageInputModel
    {
        // اسم المرسل: اختياري، ولو فاضي الأكشن بياخده من الـ Session أو بيكتب "زائر"
        public string? SenderName { get; set; }

        // نص رسالة الدعم نفسها
        public string? Message { get; set; }

        // نوع الرسالة وعنوانها ومصدرها (من نافذة "محتاج مساعدة؟")
        public string? Kind { get; set; }
        public string? Subject { get; set; }
        public string? Source { get; set; }

        // الصفحة اللي المستخدم يرجع لها بعد الإرسال
        // الأكشن بيستخدم LocalRedirect عشان يقبل روابط من نفس الموقع بس، وده بيمنع إن حد يبعتك لموقع تاني
        public string? ReturnUrl { get; set; }
    }
}