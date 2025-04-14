// Add this to your main.js or create a new file called product-animations.js
document.addEventListener('DOMContentLoaded', function () {
    // Product hover effects
    const productItems = document.querySelectorAll('.item');

    productItems.forEach(item => {
        item.addEventListener('mouseenter', function () {
            this.style.transition = 'transform 0.3s ease';
            this.style.transform = 'translateY(-10px)';
            this.style.boxShadow = '0 10px 20px rgba(0,0,0,0.1)';
        });

        item.addEventListener('mouseleave', function () {
            this.style.transform = 'translateY(0)';
            this.style.boxShadow = 'none';
        });
    });
});
// Create a new file called counter-animation.js
document.addEventListener('DOMContentLoaded', function () {
    // Add data attributes to your HTML first
    const trustSection = document.querySelector('.trust-badges');
    if (!trustSection) return;

    // Add these counters to your HTML
    const counterHTML = `
    <div class="counter-container">
        <div class="counter-item">
            <span class="counter-number" data-count="5000">0</span>
            <span class="counter-label">Happy Customers</span>
        </div>
        <div class="counter-item">
            <span class="counter-number" data-count="150">0</span>
            <span class="counter-label">Products</span>
        </div>
        <div class="counter-item">
            <span class="counter-number" data-count="15">0</span>
            <span class="counter-label">Years Experience</span>
        </div>
    </div>`;

    trustSection.insertAdjacentHTML('afterend', counterHTML);

    // Animation function
    function animateCounters() {
        const counters = document.querySelectorAll('.counter-number');
        const speed = 200; // The lower the faster

        counters.forEach(counter => {
            const target = +counter.getAttribute('data-count');
            const count = +counter.innerText;
            const increment = target / speed;

            if (count < target) {
                counter.innerText = Math.ceil(count + increment);
                setTimeout(() => animateCounters(), 1);
            } else {
                counter.innerText = target;
            }
        });
    }

    // Scroll animation trigger
    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                animateCounters();
                observer.unobserve(entry.target);
            }
        });
    });

    const counterContainer = document.querySelector('.counter-container');
    if (counterContainer) {
        observer.observe(counterContainer);
    }
});

// Replace or update your existing health.js
document.addEventListener('DOMContentLoaded', function () {
    const calculateBtn = document.getElementById('calculateBtn');
    const resultsDiv = document.getElementById('results');

    if (!calculateBtn) return;

    calculateBtn.addEventListener('click', function () {
        const age = parseInt(document.getElementById('age').value);
        const height = parseInt(document.getElementById('height').value);
        const weight = parseInt(document.getElementById('weight').value);
        const gender = document.getElementById('gender').value;

        // Validation
        if (!age || !height || !weight) {
            resultsDiv.innerHTML = '<p class="error-message">Please fill in all fields</p>';
            return;
        }

        // Calculate BMI
        const bmi = calculateBMI(weight, height);
        const bmiCategory = getBMICategory(bmi);

        // Calculate ideal weight
        const idealWeight = calculateIdealWeight(height, gender);

        // Calculate daily calories
        const dailyCalories = calculateDailyCalories(weight, height, age, gender);

        // Display results with animation
        resultsDiv.innerHTML = '';

        // Create and append elements with animation
        setTimeout(() => {
            addResultItem('BMI', bmi.toFixed(1), bmiCategory, getBMIColor(bmiCategory));
        }, 200);

        setTimeout(() => {
            addResultItem('Ideal Weight', `${idealWeight.toFixed(1)} kg`, '', '#28a745');
        }, 600);

        setTimeout(() => {
            addResultItem('Est. Daily Calories', `${dailyCalories.toFixed(0)} kcal`, 'For maintenance', '#17a2b8');
        }, 1000);

        // Add health recommendations based on results
        setTimeout(() => {
            const recommendations = getRecommendations(bmiCategory, age);
            const recDiv = document.createElement('div');
            recDiv.className = 'health-recommendations';
            recDiv.innerHTML = `
                <h4>Recommendations</h4>
                <ul>
                    ${recommendations.map(rec => `<li>${rec}</li>`).join('')}
                </ul>
            `;
            resultsDiv.appendChild(recDiv);
            recDiv.style.opacity = 0;
            setTimeout(() => { recDiv.style.opacity = 1; }, 100);
        }, 1400);
    });

    function addResultItem(label, value, subtext, color) {
        const resultItem = document.createElement('div');
        resultItem.className = 'result-item';
        resultItem.innerHTML = `
            <div class="result-label">${label}</div>
            <div class="result-value" style="color: ${color}">${value}</div>
            <div class="result-subtext">${subtext}</div>
        `;
        resultsDiv.appendChild(resultItem);
        resultItem.style.opacity = 0;
        resultItem.style.transform = 'translateY(20px)';

        setTimeout(() => {
            resultItem.style.transition = 'all 0.5s ease';
            resultItem.style.opacity = 1;
            resultItem.style.transform = 'translateY(0)';
        }, 50);
    }

    // BMI calculation function
    function calculateBMI(weight, height) {
        return (weight / ((height / 100) * (height / 100)));
    }

    // BMI categorization
    function getBMICategory(bmi) {
        if (bmi < 18.5) return 'Underweight';
        if (bmi < 25) return 'Normal Weight';
        if (bmi < 30) return 'Overweight';
        return 'Obese';
    }

    // Color coding for BMI
    function getBMIColor(category) {
        if (category === 'Underweight') return '#ffc107';
        if (category === 'Normal Weight') return '#28a745';
        if (category === 'Overweight') return '#fd7e14';
        return '#dc3545';
    }

    // Ideal weight calculation (Hamwi formula)
    function calculateIdealWeight(height, gender) {
        if (gender === 'Male') {
            return 48 + 2.7 * ((height - 152.4) / 2.54);
        } else {
            return 45.5 + 2.2 * ((height - 152.4) / 2.54);
        }
    }

    // Daily calorie calculation (Harris-Benedict equation)
    function calculateDailyCalories(weight, height, age, gender) {
        let bmr;
        if (gender === 'Male') {
            bmr = 88.362 + (13.397 * weight) + (4.799 * height) - (5.677 * age);
        } else {
            bmr = 447.593 + (9.247 * weight) + (3.098 * height) - (4.330 * age);
        }

        // Assuming moderate activity level (1.55)
        return bmr * 1.55;
    }

    // Get recommendations based on BMI and age
    function getRecommendations(bmiCategory, age) {
        let recommendations = [];

        // Base recommendations for everyone
        recommendations.push('Stay hydrated by drinking 8 glasses of water daily');

        if (bmiCategory === 'Underweight') {
            recommendations.push('Increase calorie intake with nutrient-dense foods');
            recommendations.push('Consider protein supplements to build muscle mass');
            recommendations.push('Consult with a nutritionist for a personalized diet plan');
        } else if (bmiCategory === 'Normal Weight') {
            recommendations.push('Maintain balanced diet with plenty of fruits and vegetables');
            recommendations.push('Regular exercise for 150 minutes per week');
        } else if (bmiCategory === 'Overweight') {
            recommendations.push('Increase physical activity to 30 minutes daily');
            recommendations.push('Reduce intake of processed foods and sugary drinks');
            recommendations.push('Consider monitoring portion sizes');
        } else {
            recommendations.push('Consult with a healthcare provider for a weight management plan');
            recommendations.push('Focus on gradual, sustainable weight loss (1-2 lbs per week)');
            recommendations.push('Incorporate both cardio and strength training exercises');
        }

        // Age-specific recommendations
        if (age > 50) {
            recommendations.push('Regular health screenings are essential at your age');
            recommendations.push('Consider calcium and vitamin D supplements for bone health');
        }

        return recommendations;
    }
});
// Create a new file called smooth-scroll.js
document.addEventListener('DOMContentLoaded', function () {
    // Smooth scrolling for all anchor links
    document.querySelectorAll('a[href^="#"]').forEach(anchor => {
        anchor.addEventListener('click', function (e) {
            e.preventDefault();

            const targetId = this.getAttribute('href');
            if (targetId === '#') return;

            const targetElement = document.querySelector(targetId);
            if (!targetElement) return;

            window.scrollTo({
                top: targetElement.offsetTop - 100,
                behavior: 'smooth'
            });
        });
    });

    // Back to top button that appears when scrolling down
    const body = document.querySelector('body');
    const backToTopBtn = document.createElement('button');
    backToTopBtn.innerHTML = '<i class="fas fa-arrow-up"></i>';
    backToTopBtn.className = 'back-to-top';
    backToTopBtn.style.display = 'none';
    body.appendChild(backToTopBtn);

    // Show/hide button based on scroll position
    window.addEventListener('scroll', function () {
        if (window.pageYOffset > 300) {
            if (backToTopBtn.style.display === 'none') {
                backToTopBtn.style.display = 'block';
                setTimeout(() => {
                    backToTopBtn.style.opacity = '1';
                }, 10);
            }
        } else {
            backToTopBtn.style.opacity = '0';
            setTimeout(() => {
                backToTopBtn.style.display = 'none';
            }, 300);
        }
    });

    // Scroll to top when button is clicked
    backToTopBtn.addEventListener('click', function () {
        window.scrollTo({
            top: 0,
            behavior: 'smooth'
        });
    });
});
