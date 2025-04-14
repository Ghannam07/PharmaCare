// Consolidated theme toggle and other functionality
document.addEventListener('DOMContentLoaded', function () {
    // Theme toggle functionality
    const themeToggleBtn = document.getElementById('theme-toggle-btn');
    const moonIcon = document.querySelector('.moon-icon');
    const sunIcon = document.querySelector('.sun-icon');

    // Ensure elements exist
    if (!themeToggleBtn || !moonIcon || !sunIcon) {
        console.error('Theme toggle elements not found. Check your HTML.');
    } else {
        // Set up icon styling for animations
        moonIcon.style.transition = 'transform 0.3s ease, opacity 0.3s ease';
        sunIcon.style.transition = 'transform 0.3s ease, opacity 0.3s ease';

        // Function to update icons with animation
        function updateIconsWithAnimation(isDarkMode) {
            if (isDarkMode) {
                // Show sun icon (for dark mode)
                moonIcon.style.opacity = '0';
                moonIcon.style.transform = 'rotate(-45deg) scale(0.5)';
                setTimeout(() => {
                    moonIcon.style.display = 'none';
                    sunIcon.style.display = 'inline';
                    setTimeout(() => {
                        sunIcon.style.opacity = '1';
                        sunIcon.style.transform = 'rotate(0) scale(1)';
                    }, 10);
                }, 150);
            } else {
                // Show moon icon (for light mode)
                sunIcon.style.opacity = '0';
                sunIcon.style.transform = 'rotate(45deg) scale(0.5)';
                setTimeout(() => {
                    sunIcon.style.display = 'none';
                    moonIcon.style.display = 'inline';
                    setTimeout(() => {
                        moonIcon.style.opacity = '1';
                        moonIcon.style.transform = 'rotate(0) scale(1)';
                    }, 10);
                }, 150);
            }
        }

        // Add transition for body class changes
        document.body.style.transition = 'background-color 0.3s ease, color 0.3s ease';

        // Check for saved theme preference or default to light mode
        const savedTheme = localStorage.getItem('theme') || 'light';
        const isDarkMode = savedTheme === 'dark';

        // Apply the saved theme
        document.body.classList.toggle('dark-mode', isDarkMode);

        // Set initial icon states
        if (isDarkMode) {
            moonIcon.style.display = 'none';
            sunIcon.style.display = 'inline';
            sunIcon.style.opacity = '1';
            sunIcon.style.transform = 'rotate(0) scale(1)';
        } else {
            moonIcon.style.display = 'inline';
            sunIcon.style.display = 'none';
            moonIcon.style.opacity = '1';
            moonIcon.style.transform = 'rotate(0) scale(1)';
        }

        // Toggle theme when button is clicked
        themeToggleBtn.addEventListener('click', function () {
            const newDarkMode = !document.body.classList.contains('dark-mode');
            document.body.classList.toggle('dark-mode');

            // Update localStorage
            localStorage.setItem('theme', newDarkMode ? 'dark' : 'light');

            // Update icons with animation
            updateIconsWithAnimation(newDarkMode);

            // Update UI elements that depend on theme
            updateUIForTheme(newDarkMode);
        });

        // Initialize UI based on current theme
        updateUIForTheme(isDarkMode);
    }

    // Function to update other UI elements based on theme
    function updateUIForTheme(isDarkMode) {
        // Update slider colors if slider exists
        if (window.jQuery && $('#slider-range').length) {
            if (isDarkMode) {
                $('.ui-widget-header').css('background', '#dc3545');
                $('.ui-widget-content').css('background', '#555');
                $('#amount').css({
                    'color': '#f5f5f5',
                    'background-color': 'transparent'
                });
            } else {
                $('.ui-widget-header').css('background', '#dc3545');
                $('.ui-widget-content').css('background', '');
                $('#amount').css({
                    'color': '',
                    'background-color': 'white'
                });
            }
        }
    }

    // Add product badges hover effect
    const productItems = document.querySelectorAll('.item');
    if (productItems && productItems.length > 0) {
        productItems.forEach(item => {
            // Set initial opacity for badges
            const badges = item.querySelector('.medication-badges');
            if (badges) {
                badges.style.opacity = '0.7';
            }

            // Handle hover effects
            item.addEventListener('mouseenter', function () {
                const badges = this.querySelector('.medication-badges');
                if (badges) {
                    badges.style.opacity = '1';
                }
            });

            item.addEventListener('mouseleave', function () {
                const badges = this.querySelector('.medication-badges');
                if (badges) {
                    badges.style.opacity = '0.7';
                }
            });
        });
    }

    // Initialize tooltips if Bootstrap is available
    if (typeof bootstrap !== 'undefined' && bootstrap.Tooltip) {
        const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        tooltipTriggerList.map(function (tooltipTriggerEl) {
            return new bootstrap.Tooltip(tooltipTriggerEl);
        });
    }

    // Sticky header functionality
    const header = document.querySelector('.site-navbar');
    const body = document.body;
    const headerHeight = header ? header.offsetHeight : 0;

    window.addEventListener('scroll', function () {
        if (header) {
            if (window.scrollY > 100) { // Start sticking after scrolling 100px
                header.classList.add('sticky-header');
                body.classList.add('has-sticky-header');
                body.style.paddingTop = headerHeight + 'px';
            } else {
                header.classList.remove('sticky-header');
                body.classList.remove('has-sticky-header');
                body.style.paddingTop = '0';
            }
        }
    });

    // Price range slider with color adaptation for dark mode
    if (window.jQuery && $.fn.slider) {
        $("#slider-range").slider({
            range: true,
            min: 0,
            max: 200,
            values: [0, 150],
            slide: function (event, ui) {
                $("#amount").val("$" + ui.values[0] + " - $" + ui.values[1]);
                filterByPrice(ui.values[0], ui.values[1]);
            }
        });

        $("#amount").val("$" + $("#slider-range").slider("values", 0) +
            " - $" + $("#slider-range").slider("values", 1));
    }

    // Filter by reference functionality
    if (window.jQuery) {
        $('.dropdown-item').click(function (e) {
            e.preventDefault();

            // Update dropdown button text
            const selectedSort = $(this).text();
            $('#dropdownMenuReference').text(selectedSort);

            // Get sort method
            const sortMethod = $(this).data('sort');
            sortProducts(sortMethod);
        });
    }

    // Function to filter products by price
    function filterByPrice(minPrice, maxPrice) {
        if (!window.jQuery) return;

        $('.item').each(function () {
            const priceText = $(this).find('.price').text();
            let price;

            // Handle items with sale prices
            if (priceText.includes('—')) {
                price = parseFloat(priceText.split('—')[1].trim().replace('$', ''));
            } else {
                price = parseFloat(priceText.replace('$', ''));
            }

            if (price >= minPrice && price <= maxPrice) {
                $(this).show();
            } else {
                $(this).hide();
            }
        });
    }

    // Function to sort products
    function sortProducts(sortMethod) {
        if (!window.jQuery) return;

        const products = $('.product-container').children('.item').get();

        products.sort(function (a, b) {
            switch (sortMethod) {
                case 'name-asc':
                    return $(a).data('name').localeCompare($(b).data('name'));
                case 'name-desc':
                    return $(b).data('name').localeCompare($(a).data('name'));
                case 'price-asc':
                    return $(a).data('price') - $(b).data('price');
                case 'price-desc':
                    return $(b).data('price') - $(a).data('price');
                default:
                    return 0;
            }
        });

        // Re-append sorted products
        $.each(products, function (i, item) {
            $('.product-container').append(item);
        });
    }

    // Sticky navbar functionality
    const siteNavbar = document.querySelector('.site-navbar');
    let navbarHeight = 0;

    if (siteNavbar) {
        navbarHeight = siteNavbar.offsetHeight;

        window.addEventListener('scroll', function () {
            if (window.scrollY > 100) {
                siteNavbar.classList.add('sticky-navbar');
                body.classList.add('has-sticky-navbar');
                body.style.paddingTop = navbarHeight + 'px';
            } else {
                siteNavbar.classList.remove('sticky-navbar');
                body.classList.remove('has-sticky-navbar');
                body.style.paddingTop = '0';
            }
        });
    }

    // Handle pagination
    if (window.jQuery) {
        $('.site-block-27 ul li a').click(function (e) {
            e.preventDefault();

            // Remove active class from current active
            $('.site-block-27 ul li.active').removeClass('active');

            // Add active class to clicked element's parent li
            $(this).parent('li').addClass('active');

            // Here you would typically load the next page of products
            // For demo purposes, we'll just scroll to top
            $('html, body').animate({
                scrollTop: $('.product-container').offset().top - 100
            }, 500);
        });
    }

    // Page Loader
    const pageLoader = document.getElementById('page-loader');
    if (pageLoader) {
        setTimeout(function () {
            pageLoader.style.opacity = '0';
            setTimeout(function () {
                pageLoader.style.display = 'none';
            }, 500);
        }, 1000);
    }

    // Initialize cart
    let cartCount = 0;
    let cartItems = JSON.parse(localStorage.getItem('cartItems')) || [];
    updateCartCount();

    // Add to cart functionality
    document.querySelectorAll('.add-to-cart').forEach(button => {
        button.addEventListener('click', function () {
            const product = this.getAttribute('data-product');
            const price = parseFloat(this.getAttribute('data-price'));

            cartItems.push({ product, price, quantity: 1 });
            localStorage.setItem('cartItems', JSON.stringify(cartItems));

            cartCount++;
            updateCartCount();
            showToast(`${product} added to cart!`);
        });
    });

    // Update cart count
    function updateCartCount() {
        const cartCountElement = document.getElementById('cart-count');
        if (cartCountElement) {
            cartCountElement.textContent = cartItems.length;
        }
    }

    // Toast notification
    function showToast(message) {
        const toast = document.getElementById('toast-notification');
        if (toast) {
            const toastMessage = document.getElementById('toast-message');
            if (toastMessage) {
                toastMessage.textContent = message;
            }
            toast.classList.add('show');

            setTimeout(() => {
                toast.classList.remove('show');
            }, 3000);
        }
    }

    // Health calculator
    const calculateBtn = document.getElementById('calculateBtn');
    if (calculateBtn) {
        calculateBtn.addEventListener('click', function () {
            const age = document.getElementById('age').value;
            const height = document.getElementById('height').value;
            const weight = document.getElementById('weight').value;
            const gender = document.getElementById('gender').value;
            const calculatorLoader = document.getElementById('calculator-loader');
            const results = document.getElementById('results');

            if (!age || !height || !weight) {
                showToast('Please fill all fields');
                return;
            }

            if (calculatorLoader) {
                calculatorLoader.style.display = 'block';
            }

            setTimeout(function () {
                // Calculate BMI
                const heightInM = height / 100;
                const bmi = (weight / (heightInM * heightInM)).toFixed(1);

                // Display results
                if (results) {
                    results.innerHTML = `
                        <h4>Your Results</h4>
                        <p>BMI: <strong>${bmi}</strong></p>
                        <p>Status: <span class="badge ${bmi < 18.5 ? 'badge-warning' : bmi < 25 ? 'badge-success' : 'badge-danger'}">
                            ${bmi < 18.5 ? 'Underweight' : bmi < 25 ? 'Normal' : 'Overweight'}
                        </span></p>
                        <p class="mt-3">Recommendations: ${getRecommendations(bmi, gender)}</p>
                    `;

                    results.style.display = 'block';
                }

                if (calculatorLoader) {
                    calculatorLoader.style.display = 'none';
                }
            }, 1000);
        });
    }

    function getRecommendations(bmi, gender) {
        if (bmi < 18.5) return 'Consider nutritional supplements';
        if (bmi < 25) return 'Maintain your healthy lifestyle!';
        return 'Consult our weight management products';
    }

    // Chat widget
    const chatButton = document.getElementById('chat-button');
    const chatPanel = document.getElementById('chat-panel');
    const closeChat = document.getElementById('close-chat');

    if (chatButton && chatPanel) {
        chatButton.addEventListener('click', function () {
            chatPanel.style.display = chatPanel.style.display === 'none' ? 'block' : 'none';
        });

        if (closeChat) {
            closeChat.addEventListener('click', function () {
                chatPanel.style.display = 'none';
            });
        }
    }

    // Back to top button
    const backToTop = document.getElementById('back-to-top');
    if (backToTop) {
        window.addEventListener('scroll', function () {
            if (window.pageYOffset > 300) {
                backToTop.style.display = 'flex';
                backToTop.classList.add('active');
            } else {
                backToTop.style.display = 'none';
                backToTop.classList.remove('active');
            }
        });

        backToTop.addEventListener('click', function (e) {
            e.preventDefault();
            window.scrollTo({ top: 0, behavior: 'smooth' });
        });
    }
    // Fade in elements on scroll
    function checkFadeIn() {
        document.querySelectorAll('.fade-in').forEach(element => {
            const elementTop = element.getBoundingClientRect().top;
            const windowHeight = window.innerHeight;

            if (elementTop < windowHeight - 100) {
                element.classList.add('visible');
            }
        });
    }

    window.addEventListener('scroll', checkFadeIn);
    checkFadeIn(); // Initial check
});
document.addEventListener('DOMContentLoaded', function () {
    const messageInput = document.getElementById('message-input');
    const sendButton = document.getElementById('send-button');
    const chatMessages = document.getElementById('chat-messages');

    // Send message on button click
    sendButton.addEventListener('click', sendMessage);

    // Send message on pressing Enter key
    messageInput.addEventListener('keypress', function (e) {
        if (e.key === 'Enter') {
            sendMessage();
        }
    });

    function sendMessage() {
        const message = messageInput.value.trim();

        if (message !== '') {
            // Create a new message element
            const messageElement = document.createElement('div');
            messageElement.textContent = message;
            messageElement.classList.add('message');

            // Append to chat area
            chatMessages.appendChild(messageElement);

            // Clear input
            messageInput.value = '';

            // Auto-scroll to bottom
            chatMessages.scrollTop = chatMessages.scrollHeight;
        }
    }
});



const messageInput = document.getElementById('message-input');
const sendButton = document.getElementById('send-button');
const chatMessages = document.getElementById('chat-messages');

sendButton.addEventListener('click', sendMessage);
messageInput.addEventListener('keypress', function (e) {
    if (e.key === 'Enter') {
        sendMessage();
    }
});

function sendMessage() {
    const message = messageInput.value.trim();

    if (message !== '') {
        // Create timestamp (e.g., "2:30 PM")
        const timestamp = new Date().toLocaleTimeString([], {
            hour: '2-digit',
            minute: '2-digit'
        });

        // Create message element with timestamp
        const messageElement = document.createElement('div');
        messageElement.innerHTML = `
                    <span class="message-text">${message}</span>
                    <span class="message-time">${timestamp}</span>
                `;
        messageElement.classList.add('message');

        // Append to chat area
        chatMessages.appendChild(messageElement);

        // Clear input and scroll to bottom
        messageInput.value = '';
        chatMessages.scrollTop = chatMessages.scrollHeight;
    }
} messageElement.classList.add('message', 'sent');
// Improved Sidebar Navigation JavaScript
document.addEventListener('DOMContentLoaded', function () {
    // Get elements
    const sidebarToggle = document.getElementById('sidebar-toggle');
    const sidebar = document.querySelector('.sidebar-nav');
    const closeSidebar = document.querySelector('.close-sidebar');
    const overlay = document.querySelector('.sidebar-overlay');
    const sidebarItems = document.querySelectorAll('.sidebar-item.has-submenu');

    // Function to open sidebar
    function openSidebar() {
        sidebar.classList.add('active');
        overlay.classList.add('active');
        document.body.style.overflow = 'hidden'; // Prevent scrolling
    }

    // Function to close sidebar
    function closeSidebarFunc() {
        sidebar.classList.remove('active');
        overlay.classList.remove('active');
        document.body.style.overflow = ''; // Re-enable scrolling
    }

    // Toggle sidebar visibility
    sidebarToggle.addEventListener('click', function (e) {
        e.preventDefault();
        openSidebar();
    });

    // Close sidebar when clicking the close button
    closeSidebar.addEventListener('click', function () {
        closeSidebarFunc();
    });

    // Close sidebar when clicking the overlay
    overlay.addEventListener('click', function () {
        closeSidebarFunc();
    });

    // Close sidebar when pressing Escape key
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && sidebar.classList.contains('active')) {
            closeSidebarFunc();
        }
    });

    // Toggle submenu visibility
    sidebarItems.forEach(function (item) {
        const link = item.querySelector('.sidebar-link');
        const submenu = item.querySelector('.submenu');

        link.addEventListener('click', function (e) {
            e.preventDefault();

            // Toggle current submenu
            item.classList.toggle('open');
            submenu.classList.toggle('active');
        });
    });

    // Close all submenus when sidebar is closed
    sidebar.addEventListener('transitionend', function () {
        if (!sidebar.classList.contains('active')) {
            sidebarItems.forEach(function (item) {
                item.classList.remove('open');
                item.querySelector('.submenu').classList.remove('active');
            });
        }
    });
}); document.addEventListener('DOMContentLoaded', function () {
    // Get elements
    const sidebarToggle = document.getElementById('sidebar-toggle');
    const sidebar = document.querySelector('.sidebar-nav');
    const closeSidebar = document.querySelector('.close-sidebar');
    const overlay = document.querySelector('.sidebar-overlay');
    const sidebarItems = document.querySelectorAll('.sidebar-item.has-submenu');

    // Check if elements exist to avoid errors
    if (!sidebarToggle || !sidebar || !closeSidebar || !overlay) {
        console.error('Sidebar elements not found');
        return;
    }

    console.log('Sidebar initialized');

    // Function to open sidebar
    function openSidebar() {
        console.log('Opening sidebar');
        sidebar.classList.add('active');
        overlay.classList.add('active');
        document.body.style.overflow = 'hidden'; // Prevent scrolling
    }

    // Function to close sidebar
    function closeSidebarFunc() {
        console.log('Closing sidebar');
        sidebar.classList.remove('active');
        overlay.classList.remove('active');
        document.body.style.overflow = ''; // Re-enable scrolling
    }

    // Toggle sidebar visibility - use click instead of addEventListener for better compatibility
    sidebarToggle.onclick = function (e) {
        e.preventDefault();
        console.log('Toggle button clicked');
        openSidebar();
    };

    // Close sidebar when clicking the close button
    closeSidebar.onclick = function () {
        closeSidebarFunc();
    };

    // Close sidebar when clicking the overlay
    overlay.onclick = function () {
        closeSidebarFunc();
    };

    // Toggle submenu visibility
    sidebarItems.forEach(function (item) {
        const link = item.querySelector('.sidebar-link');
        const submenu = item.querySelector('.submenu');

        if (link && submenu) {
            link.onclick = function (e) {
                e.preventDefault();
                item.classList.toggle('open');
                submenu.classList.toggle('active');
            };
        }
    });
});