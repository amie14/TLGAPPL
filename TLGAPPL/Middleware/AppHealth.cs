namespace TLGAPP.Middleware
{
    // هذا كلاس بسيط جدًا وثابت للوصول إليه من أي مكان
    public static class AppHealth
    {
        // هذا المتغير سيكون 'صحيحًا' فقط عندما تكون قاعدة البيانات جاهزة
        public static volatile bool IsDatabaseReady = false;
    }
}