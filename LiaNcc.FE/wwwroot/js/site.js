// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Utility per determinare la lingua attiva dall'elemento html o dall'URL
function getCurrentCulture() {
    const htmlLang = document.documentElement.lang;
    if (htmlLang && htmlLang.toLowerCase().startsWith('en')) {
        return 'en';
    }
    const path = window.location.pathname.toLowerCase();
    if (path === '/en' || path.startsWith('/en/')) {
        return 'en';
    }
    return 'it';
}

// Inizializzazione globale per tutti i calendari VIP del sito
document.addEventListener('DOMContentLoaded', function() {
    const currentLang = getCurrentCulture();

    // Cerca tutti gli input con la classe "luxury-datepicker" e li attiva
    flatpickr(".luxury-datepicker", {
        locale: currentLang,
        dateFormat: "d/m/Y",    
        minDate: "today",       
        disableMobile: "true"   
    });
});