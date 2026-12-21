// Blazor passes a rendered dialog element to the browser for native modal focus and keyboard handling.
window.showReview = (dialog) => dialog.showModal();
// Save the workshop language for future page loads and update the current document immediately.
window.setArabic = (arabic, reload = false) => {
  const lang = arabic ? "ar" : "en";
  document.cookie =
    "WorkshopLanguage=" +
    lang +
    "; Max-Age=31536000; Path=/; SameSite=Strict";
  document.documentElement.lang = lang;
  document.documentElement.dir = arabic ? "rtl" : "ltr";
  // The static role selector reloads to get translated markup. Interactive pages update through Blazor.
  if (reload) location.reload();
};
window.isArabic = () => document.documentElement.lang === "ar";

