# طابور العيادة | Clinic Queue C#

> 🌐 **Portfolio:** [see this project in my 3D portfolio](https://thanoon-pro.netlify.app/app/clinic-queue) · [all my work](https://thanoon-pro.netlify.app/)

نسخة C# مستقلة مستوحاة من تطبيق طابور العيادة. تستهدف Android وWindows من مشروع .NET MAUI واحد، بواجهة عربية من اليمين لليسار. لا تغيّر التطبيق الأصلي ولا تقرأ بياناته.

## تجربة الاستخدام

1. اضغط **إصدار تذكرة** عدة مرات. الأرقام تبدأ من ٠٠١ وتضاف لنهاية الطابور.
2. اضغط **نداء التالي** لعرض أقدم رقم في محطة النداء. التطبيق يعرض الرقم على الشاشة فقط؛ لا يوجد نداء صوتي.
3. اضغط **إنهاء الحالية** قبل نداء تذكرة جديدة.
4. أغلق التطبيق وأعد فتحه: التذكرة الحالية، الدور، وآخر ثماني تذاكر مكتملة تبقى متاحة.
5. بعد إكمال كل التذاكر، يظهر زر **بدء طابور جديد** كخيار مفعّل. التأكيد يمسح سجل الجولة ويعيد الترقيم إلى ٠٠١.

التطبيق يعمل أوفلاين على جهاز واحد. لا حسابات، لا تسجيل أسماء أو أرقام هواتف، لا ربط بين الأجهزة، لا حجز إلكتروني، ولا استيراد من التطبيق الأصلي. السجل المحلي clinic-queue-csharp-v1.json يتضمن الأرقام والعدادات فقط، وليس مشفّراً. ليس نظام سجلات مرضى. إذا تلف السجل، التطبيق يوقف أزرار التعديل بدل الكتابة فوقه.

## البناء

- المتطلبات: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) و[.NET MAUI workloads](https://learn.microsoft.com/dotnet/maui/get-started/installation?view=net-maui-10.0).
- Android: أدوات Android SDK Platform 36 وJDK 21، أدنى تشغيل API 24، معرّف مستقل com.thanoon.clinicqueue.csharp.
- Windows: Windows وWindows SDK وأدوات MAUI/WinUI. مشروع غير محزّم، وليس ملف تثبيت مستقل.

    dotnet workload install maui-android
    dotnet build src/ClinicQueue.App/ClinicQueue.App.csproj -f net10.0-android -p:ClinicQueueAndroidOnly=true -c Debug
    adb install -r src/ClinicQueue.App/bin/Debug/net10.0-android/com.thanoon.clinicqueue.csharp-Signed.apk

معرّف التطبيق يتيح تثبيته منفصلاً عن تطبيق العيادة الأصلي. APK الموقّع بتوقيع Debug للتجربة، وليس حزمة إصدار المتجر.

    dotnet workload install maui-windows
    dotnet build src/ClinicQueue.App/ClinicQueue.App.csproj -f net10.0-windows10.0.19041.0 -p:ClinicQueueWindowsOnly=true -c Debug
    dotnet run --project src/ClinicQueue.App/ClinicQueue.App.csproj -f net10.0-windows10.0.19041.0 -p:ClinicQueueWindowsOnly=true

تقدر تشغّله من Visual Studio باختيار Windows Machine أو جهاز Android متصل. اعتبر تثبيت التطبيق على جهاز فعلي وتدقيق الواجهة RTL جزءاً من اختبار قبول الإصدار.

## الاختبارات بدون MAUI

    dotnet run --project tests/ClinicQueue.Smoke/ClinicQueue.Smoke.csproj

تغطي ترتيب FIFO، منع استبدال التذكرة النشطة، الاستعادة بعد الإغلاق، الحفاظ على الملفات عند أخطاء الإدخال، وحدّ ترقيم التذاكر، ومعاينة السجل وإعادة بدء الطابور. لا تتطلب أجهزة أو حزم اختبار خارجية.
