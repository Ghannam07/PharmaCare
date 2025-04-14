 document.addEventListener('DOMContentLoaded', function () {
        // Check for saved theme preference
        const currentTheme = localStorage.getItem('theme') || 'light';
        const moonIcon = document.querySelector('.moon-icon');
        const sunIcon = document.querySelector('.sun-icon');

        // Apply saved theme
        if (currentTheme === 'dark') {
            document.body.classList.add('dark-mode');
            moonIcon.style.display = 'none';
            sunIcon.style.display = 'inline';
        }

        // Toggle theme button
        document.getElementById('theme-toggle-btn').addEventListener('click', function () {
            document.body.classList.toggle('dark-mode');

            if (document.body.classList.contains('dark-mode')) {
                localStorage.setItem('theme', 'dark');
                moonIcon.style.display = 'none';
                sunIcon.style.display = 'inline';
            } else {
                localStorage.setItem('theme', 'light');
                moonIcon.style.display = 'inline';
                sunIcon.style.display = 'none';
            }
        });

        // Price range slider with color adaptation for dark mode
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

        // Update slider-range colors for dark mode
        function updateSliderColors() {
            if (document.body.classList.contains('dark-mode')) {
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

        // Call initially and on theme toggle
        updateSliderColors();
        document.getElementById('theme-toggle-btn').addEventListener('click', updateSliderColors);

        // Filter by reference functionality
        $('.dropdown-item').click(function (e) {
            e.preventDefault();

            // Update dropdown button text
            const selectedSort = $(this).text();
            $('#dropdownMenuReference').text(selectedSort);

            // Get sort method
            const sortMethod = $(this).data('sort');
            sortProducts(sortMethod);
        });

        // Function to filter products by price
        function filterByPrice(minPrice, maxPrice) {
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
     // Replace the existing sticky navbar code with this:
     const header = document.querySelector('.site-navbar');
     const body = document.body;
     let headerHeight = 0;

     if (header) {
         headerHeight = header.offsetHeight;

         window.addEventListener('scroll', function () {
             if (window.scrollY > 100) {
                 header.classList.add('sticky-navbar');
                 body.classList.add('has-sticky-navbar');
                 body.style.paddingTop = headerHeight + 'px';
             } else {
                 header.classList.remove('sticky-navbar');
                 body.classList.remove('has-sticky-navbar');
                 body.style.paddingTop = '0';
             }
         });
     }
        // Handle pagination
        $('.site-block-27 ul li a').click(function(e) {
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
    });