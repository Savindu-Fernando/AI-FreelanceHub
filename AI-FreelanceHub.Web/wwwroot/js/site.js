// =========================================
// AI-FREELANCEHUB AUTHENTICATION FUNCTIONS
// =========================================

document.addEventListener("DOMContentLoaded", function () {

    // Password visibility toggle
    const passwordToggles = document.querySelectorAll(".password-toggle");

    passwordToggles.forEach(function (toggle) {

        toggle.addEventListener("click", function () {

            const input = toggle
                .closest(".auth-input-wrapper")
                .querySelector(".auth-input");

            if (!input) return;

            const isPassword = input.type === "password";

            input.type = isPassword ? "text" : "password";

            toggle.textContent = isPassword ? "Hide" : "Show";

            toggle.setAttribute(
                "aria-label",
                isPassword ? "Hide password" : "Show password"
            );
        });

    });

});