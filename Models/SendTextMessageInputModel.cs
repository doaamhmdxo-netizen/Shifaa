namespace SHIFAA.Models
{
    // Input Model: بيستقبل بيانات رسالة الشات النصية
    // الفرق عن الباقي: دي بتيجي كـ JSON من كود الـ JavaScript (fetch)،
    // عشان كده الأكشن بيستخدم [FromBody] عشان يقرا الـ JSON ويحوله للكلاس ده
    // كان اسمه SendTextMessageInput، وغيرناه عشان قاعدة التسمية (اسم مفرد + Model)
    public class SendTextMessageInputModel
    {
        // رقم المستخدم اللي الرسالة رايحة له
        // int? يعني ممكن يبقى null، والأكشن بيتعامل مع الحالة دي في BuildConversationKey
        public int? ReceiverId { get; set; }

        // نص الرسالة
        // بما إن الاستقبال JSON، الاسم هنا (Text) لازم يطابق اسم الحقل اللي كود الـ JavaScript بيبعته
        public string? Text { get; set; }
    }
}