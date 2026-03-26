// Modern Animations and Interactions for MinuteLeftMeals
(function() {
    'use strict';

    // Initialize when DOM is loaded
    document.addEventListener('DOMContentLoaded', function() {
        initializeAnimations();
        initializeInteractions();
        initializeScrollEffects();
        initializeFormEnhancements();
        initializeCounters();
        initializeParallax();
    });

    // Animation Observer for scroll-triggered animations
    function initializeAnimations() {
        const observerOptions = {
            threshold: 0.1,
            rootMargin: '0px 0px -50px 0px'
        };

        const observer = new IntersectionObserver(function(entries) {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const element = entry.target;
                    
                    // Add animation classes based on element's data attributes or classes
                    if (element.classList.contains('animate-fade-in-up')) {
                        element.style.opacity = '1';
                        element.style.transform = 'translateY(0)';
                    } else if (element.classList.contains('animate-fade-in-left')) {
                        element.style.opacity = '1';
                        element.style.transform = 'translateX(0)';
                    } else if (element.classList.contains('animate-fade-in-right')) {
                        element.style.opacity = '1';
                        element.style.transform = 'translateX(0)';
                    } else if (element.classList.contains('animate-fade-in-down')) {
                        element.style.opacity = '1';
                        element.style.transform = 'translateY(0)';
                    } else if (element.classList.contains('animate-scale-in')) {
                        element.style.opacity = '1';
                        element.style.transform = 'scale(1)';
                    }
                    
                    // Add stagger effect for multiple elements
                    const siblings = element.parentElement.querySelectorAll('[class*="animate-"]');
                    siblings.forEach((sibling, index) => {
                        if (sibling === element) return;
                        setTimeout(() => {
                            sibling.style.opacity = '1';
                            sibling.style.transform = 'translateY(0) translateX(0) scale(1)';
                        }, index * 100);
                    });
                    
                    observer.unobserve(element);
                }
            });
        }, observerOptions);

        // Observe all animated elements
        document.querySelectorAll('[class*="animate-"]').forEach(element => {
            // Set initial state
            if (!element.classList.contains('animate-pulse') && !element.classList.contains('animate-float')) {
                element.style.opacity = '0';
                if (element.classList.contains('animate-fade-in-up')) {
                    element.style.transform = 'translateY(30px)';
                } else if (element.classList.contains('animate-fade-in-left')) {
                    element.style.transform = 'translateX(-30px)';
                } else if (element.classList.contains('animate-fade-in-right')) {
                    element.style.transform = 'translateX(30px)';
                } else if (element.classList.contains('animate-fade-in-down')) {
                    element.style.transform = 'translateY(-30px)';
                } else if (element.classList.contains('animate-scale-in')) {
                    element.style.transform = 'scale(0.9)';
                }
                element.style.transition = 'all 0.6s ease-out';
            }
            observer.observe(element);
        });
    }

    // Enhanced interactions
    function initializeInteractions() {
        // Enhanced button hover effects
        document.querySelectorAll('.btn').forEach(button => {
            button.addEventListener('mouseenter', function() {
                this.style.transform = 'translateY(-2px)';
                this.style.boxShadow = '0 8px 25px rgba(0,0,0,0.15)';
            });
            
            button.addEventListener('mouseleave', function() {
                this.style.transform = 'translateY(0)';
                this.style.boxShadow = '';
            });
        });

        // Card hover effects
        document.querySelectorAll('.card, .feature-card').forEach(card => {
            card.addEventListener('mouseenter', function() {
                this.style.transform = 'translateY(-10px) scale(1.02)';
                this.style.boxShadow = '0 20px 40px rgba(0,0,0,0.1)';
            });
            
            card.addEventListener('mouseleave', function() {
                this.style.transform = 'translateY(0) scale(1)';
                this.style.boxShadow = '';
            });
        });

        // Navbar scroll effect
        let lastScrollTop = 0;
        const navbar = document.querySelector('.navbar');
        if (navbar) {
            window.addEventListener('scroll', function() {
                const scrollTop = window.pageYOffset || document.documentElement.scrollTop;
                
                if (scrollTop > 100) {
                    navbar.style.background = 'rgba(255, 255, 255, 0.98)';
                    navbar.style.backdropFilter = 'blur(20px)';
                    navbar.style.boxShadow = '0 2px 20px rgba(0,0,0,0.1)';
                } else {
                    navbar.style.background = 'rgba(255, 255, 255, 0.95)';
                    navbar.style.boxShadow = '0 2px 10px rgba(0,0,0,0.1)';
                }
                
                // Hide/show navbar on scroll
                if (scrollTop > lastScrollTop && scrollTop > 200) {
                    navbar.style.transform = 'translateY(-100%)';
                } else {
                    navbar.style.transform = 'translateY(0)';
                }
                lastScrollTop = scrollTop;
            });
        }

        // Smooth scroll for anchor links
        document.querySelectorAll('a[href^="#"]').forEach(anchor => {
            anchor.addEventListener('click', function(e) {
                e.preventDefault();
                const target = document.querySelector(this.getAttribute('href'));
                if (target) {
                    target.scrollIntoView({
                        behavior: 'smooth',
                        block: 'start'
                    });
                }
            });
        });
    }

    // Scroll-triggered effects
    function initializeScrollEffects() {
        // Parallax effect for hero section
        const heroSection = document.querySelector('.hero-section');
        if (heroSection) {
            window.addEventListener('scroll', function() {
                const scrolled = window.pageYOffset;
                const parallax = scrolled * 0.5;
                heroSection.style.transform = `translateY(${parallax}px)`;
            });
        }

        // Progress indicator
        const progressBar = document.createElement('div');
        progressBar.style.cssText = `
            position: fixed;
            top: 0;
            left: 0;
            width: 0%;
            height: 3px;
            background: linear-gradient(90deg, #ff6b6b, #4ecdc4);
            z-index: 9999;
            transition: width 0.3s ease;
        `;
        document.body.appendChild(progressBar);

        window.addEventListener('scroll', function() {
            const scrollTop = document.documentElement.scrollTop || document.body.scrollTop;
            const scrollHeight = document.documentElement.scrollHeight - document.documentElement.clientHeight;
            const scrolled = (scrollTop / scrollHeight) * 100;
            progressBar.style.width = scrolled + '%';
        });
    }

    // Form enhancements
    function initializeFormEnhancements() {
        // Enhanced form controls
        document.querySelectorAll('.form-control').forEach(input => {
            // Floating label effect
            input.addEventListener('focus', function() {
                this.parentElement.classList.add('focused');
                this.style.transform = 'scale(1.02)';
                this.style.borderColor = 'var(--primary-color)';
            });
            
            input.addEventListener('blur', function() {
                this.parentElement.classList.remove('focused');
                this.style.transform = 'scale(1)';
                this.style.borderColor = '';
            });
        });

        // Star rating interactions
        document.querySelectorAll('.star-rating').forEach(rating => {
            const stars = rating.querySelectorAll('input[type="radio"]');
            const labels = rating.querySelectorAll('label');
            
            labels.forEach((label, index) => {
                label.addEventListener('mouseenter', function() {
                    // Highlight stars up to hovered one
                    labels.forEach((l, i) => {
                        if (i <= index) {
                            l.style.color = '#ffc107';
                            l.style.transform = 'scale(1.2)';
                        } else {
                            l.style.color = '';
                            l.style.transform = 'scale(1)';
                        }
                    });
                });
                
                label.addEventListener('mouseleave', function() {
                    // Reset to selected state
                    const checked = rating.querySelector('input:checked');
                    const checkedIndex = checked ? Array.from(stars).indexOf(checked) : -1;
                    
                    labels.forEach((l, i) => {
                        if (i <= checkedIndex) {
                            l.style.color = '#ffc107';
                        } else {
                            l.style.color = '';
                        }
                        l.style.transform = 'scale(1)';
                    });
                });
            });
        });
    }

    // Animated counters
    function initializeCounters() {
        const counters = document.querySelectorAll('[class*="display-"]');
        const counterObserver = new IntersectionObserver(function(entries) {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const counter = entry.target;
                    const text = counter.textContent;
                    const number = parseInt(text.replace(/\D/g, ''));
                    
                    if (number && number > 0) {
                        animateCounter(counter, 0, number, 2000, text);
                        counterObserver.unobserve(counter);
                    }
                }
            });
        });

        counters.forEach(counter => {
            counterObserver.observe(counter);
        });
    }

    function animateCounter(element, start, end, duration, originalText) {
        const startTime = performance.now();
        const suffix = originalText.replace(/[\d,]/g, '');
        
        function updateCounter(currentTime) {
            const elapsed = currentTime - startTime;
            const progress = Math.min(elapsed / duration, 1);
            
            // Easing function
            const easeOutQuart = 1 - Math.pow(1 - progress, 4);
            const current = Math.floor(start + (end - start) * easeOutQuart);
            
            element.textContent = current.toLocaleString() + suffix;
            
            if (progress < 1) {
                requestAnimationFrame(updateCounter);
            }
        }
        
        requestAnimationFrame(updateCounter);
    }

    // Parallax effects
    function initializeParallax() {
        const parallaxElements = document.querySelectorAll('.animate-float');
        
        window.addEventListener('scroll', function() {
            const scrolled = window.pageYOffset;
            
            parallaxElements.forEach(element => {
                const speed = 0.5;
                const yPos = -(scrolled * speed);
                element.style.transform = `translateY(${yPos}px)`;
            });
        });
    }

    // Loading animations
    function showLoading(element) {
        element.classList.add('loading');
        element.style.pointerEvents = 'none';
    }

    function hideLoading(element) {
        element.classList.remove('loading');
        element.style.pointerEvents = '';
    }

    // Notification system
    function showNotification(message, type = 'info', duration = 5000) {
        const notification = document.createElement('div');
        notification.className = `alert alert-${type} notification`;
        notification.style.cssText = `
            position: fixed;
            top: 20px;
            right: 20px;
            z-index: 10000;
            min-width: 300px;
            animation: slideInRight 0.3s ease-out;
            box-shadow: 0 4px 20px rgba(0,0,0,0.15);
        `;
        notification.innerHTML = `
            <i class="fas fa-${type === 'success' ? 'check-circle' : type === 'error' ? 'exclamation-circle' : 'info-circle'} me-2"></i>
            ${message}
            <button type="button" class="btn-close ms-2" onclick="this.parentElement.remove()"></button>
        `;
        
        document.body.appendChild(notification);
        
        setTimeout(() => {
            if (notification.parentElement) {
                notification.style.animation = 'slideOutRight 0.3s ease-out';
                setTimeout(() => notification.remove(), 300);
            }
        }, duration);
    }

    // Enhanced QR code interactions
    function initializeQREnhancements() {
        const qrImages = document.querySelectorAll('.qr-container img');
        qrImages.forEach(img => {
            img.addEventListener('click', function() {
                // Create modal for larger QR view
                const modal = document.createElement('div');
                modal.className = 'modal fade show';
                modal.style.display = 'block';
                modal.innerHTML = `
                    <div class="modal-dialog modal-dialog-centered">
                        <div class="modal-content">
                            <div class="modal-header">
                                <h5 class="modal-title">Pickup QR Code</h5>
                                <button type="button" class="btn-close" onclick="this.closest('.modal').remove()"></button>
                            </div>
                            <div class="modal-body text-center">
                                <img src="${this.src}" alt="QR Code" class="img-fluid">
                                <p class="mt-3">Show this QR code to the seller for pickup verification</p>
                            </div>
                        </div>
                    </div>
                `;
                document.body.appendChild(modal);
                
                // Close on backdrop click
                modal.addEventListener('click', function(e) {
                    if (e.target === modal) {
                        modal.remove();
                    }
                });
            });
        });
    }

    // Initialize QR enhancements when page loads
    setTimeout(initializeQREnhancements, 1000);

    // Expose utilities globally
    window.MinuteLeftMeals = {
        showLoading,
        hideLoading,
        showNotification,
        animateCounter
    };

    // Add custom CSS animations
    const style = document.createElement('style');
    style.textContent = `
        @keyframes slideInRight {
            from { transform: translateX(100%); opacity: 0; }
            to { transform: translateX(0); opacity: 1; }
        }
        
        @keyframes slideOutRight {
            from { transform: translateX(0); opacity: 1; }
            to { transform: translateX(100%); opacity: 0; }
        }
        
        .notification {
            animation: slideInRight 0.3s ease-out;
        }
        
        .focused .form-label {
            color: var(--primary-color);
            transform: translateY(-5px);
        }
        
        .star-rating label {
            transition: all 0.2s ease;
            cursor: pointer;
        }
        
        .star-rating label:hover {
            transform: scale(1.2);
        }
    `;
    document.head.appendChild(style);

})();
