// FORMÉ SOAP Client-side logic
let slideIndex = 1;

document.addEventListener('DOMContentLoaded', () => {
    console.log('FORMÉ SOAP Application Loaded');

    // Initialize slider if it exists on the page
    if (document.querySelector('.hero-slider')) {
        showSlides(slideIndex);

        // Auto-play slider
        setInterval(() => {
            moveSlide(1);
        }, 7000); // Change image every 7 seconds
    }
});

// Next/previous controls
window.moveSlide = function (n) {
    showSlides(slideIndex += n);
};

// Dot controls
window.currentSlide = function (n) {
    showSlides(slideIndex = n);
};

function showSlides(n) {
    let i;
    let slides = document.getElementsByClassName("slide");
    let dots = document.getElementsByClassName("dot");

    if (!slides.length) return;

    if (n > slides.length) { slideIndex = 1 }
    if (n < 1) { slideIndex = slides.length }

    for (i = 0; i < slides.length; i++) {
        slides[i].className = slides[i].className.replace(" active", "");
    }
    for (i = 0; i < dots.length; i++) {
        dots[i].className = dots[i].className.replace(" active", "");
    }

    slides[slideIndex - 1].className += " active";
    dots[slideIndex - 1].className += " active";
}
