    document.getElementById('calculateBtn').addEventListener('click', function () {
            // Get input values
            const age = parseFloat(document.getElementById('age').value);
            const height = parseFloat(document.getElementById('height').value);
            const weight = parseFloat(document.getElementById('weight').value);
            const gender = document.getElementById('gender').value;

            // Validate inputs
            if (isNaN(age) || isNaN(height) || isNaN(weight)) {
                alert('Please fill in all fields with valid numbers');
                return;
            }

            // Calculate BMI
            const bmi = weight / Math.pow(height / 100, 2);

            // Determine BMI Category
            let bmiCategory;
            if (bmi < 18.5) bmiCategory = 'Underweight';
            else if (bmi < 25) bmiCategory = 'Normal weight';
            else if (bmi < 30) bmiCategory = 'Overweight';
            else bmiCategory = 'Obese';

            // Calculate Ideal Weight (using Devine formula)
            const idealWeight = gender === 'Female'
                ? 45.5 + (2.3 * ((height / 2.54 - 60) / 2.54))
                : 50 + (2.3 * ((height / 2.54 - 60) / 2.54));

            // Display results
            const resultsDiv = document.getElementById('results');
            resultsDiv.innerHTML = `
                <p><strong>BMI:</strong> ${bmi.toFixed(1)}</p>
                <p><strong>BMI Category:</strong> ${bmiCategory}</p>
                <p><strong>Ideal Weight:</strong> ${idealWeight.toFixed(1)} kg</p>
                <p><strong>Weight Difference:</strong> ${Math.abs(idealWeight - weight).toFixed(1)} kg</p>
            `;
        });

    