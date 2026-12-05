/* UI DEMO ONLY. Backend persistence will be connected later.
 * This is a presentation fixture, not an EF entity layer or authentication.
 * Replace sessionStorage interactions with authorized PageModel handlers later.
 * Catalog IDs/names follow AIFreelanceDB_Sample_Data.sql. LKR prices are demo values;
 * the SQL schema has no Currency column. No request or database write is performed.
 */
(() => {
    "use strict";
    const root = document.querySelector(".freelancer-page");
    if (!root) return;
    const base = root.dataset.root;
    const page = root.dataset.page;
    const key = "aifreelance.freelancer.demo.v1";
    const levels = ["Beginner", "Intermediate", "Advanced", "Expert"];
    // Related AISkillCategory display values, keyed by CategoryID.
    const categories = {1:"Machine Learning",2:"Deep Learning",3:"Natural Language Processing",4:"Computer Vision",5:"Generative AI",6:"Data Analytics",7:"Reinforcement Learning",8:"Speech and Audio AI",9:"MLOps",10:"Recommender Systems"};
    const skillCatalog = [
        [1,1,"Scikit-learn"],[2,1,"XGBoost"],[3,1,"Predictive Modeling"],[4,2,"TensorFlow"],
        [5,2,"PyTorch"],[6,2,"Convolutional Neural Networks"],[7,3,"BERT and Transformers"],
        [8,3,"Text Classification"],[9,3,"spaCy"],[10,4,"OpenCV"],[11,4,"YOLO Object Detection"],
        [12,5,"Prompt Engineering"],[13,5,"LLM Fine-Tuning"],[14,6,"Power BI"],
        [15,6,"Pandas and Data Cleaning"],[16,7,"Reinforcement Learning with Gym"],
        [17,8,"Speech Recognition"],[18,9,"MLflow and Model Deployment"],[19,10,"Collaborative Filtering"]
    ].map(([SkillID,CategoryID,SkillName]) => ({SkillID,CategoryID,SkillName}));
    const serviceCatalog = [
        [1,1,"Custom ML Model Development","End-to-end development of a custom machine learning model.",50000],
        [2,6,"Predictive Analytics Dashboard","Interactive dashboard with forecasting and KPIs.",25000],
        [3,2,"Deep Learning Model Training","Training and tuning of deep neural networks.",60000],
        [4,3,"Chatbot Development","Conversational chatbot for support or sales.",35000],
        [5,3,"Sentiment Analysis System","Classifies customer feedback as positive, neutral or negative.",28000],
        [6,4,"Image Classification Solution","Model that classifies images into defined categories.",40000],
        [7,4,"Object Detection System","Detects and locates objects in images or video.",55000],
        [8,5,"Generative AI Content Tool","Tool that generates marketing or product content.",65000],
        [9,5,"LLM Fine-Tuning Service","Fine-tuning a large language model on company data.",75000],
        [10,8,"Speech-to-Text Integration","Integrates speech recognition into an application.",38000],
        [11,9,"ML Model Deployment","Deploys and monitors models in production.",42000],
        [12,10,"Recommendation Engine","Personalised product or content recommendations.",58000]
    ].map(([ServiceID,CategoryID,ServiceName,Description,BasePrice]) => ({ServiceID,CategoryID,ServiceName,Description,BasePrice}));
    const fresh = () => ({
        // UserAccount.Email is NOT a Freelancer column. No password data in the UI.
        account: {UserID:33,Email:"chesni@example.com",UserRole:"Freelancer"},
        profile: {FreelancerID:1,UserID:33,FirstName:"Chesni",LastName:"Perera",Phone:"+94 77 123 4567",
            Country:"Sri Lanka",HourlyRate:5000,Bio:"AI-focused freelancer experienced in machine learning, natural language processing and intelligent web applications.",
            JoinDate:"2026-03-01",AccountStatus:"Active",ApprovedByAdminID:1},
        skills: [
            {FreelancerID:1,SkillID:3,ProficiencyLevel:"Advanced",YearsExperience:3},
            {FreelancerID:1,SkillID:7,ProficiencyLevel:"Intermediate",YearsExperience:2},
            {FreelancerID:1,SkillID:5,ProficiencyLevel:"Expert",YearsExperience:4},
            {FreelancerID:1,SkillID:10,ProficiencyLevel:"Intermediate",YearsExperience:2}
        ],
        services: [{FreelancerID:1,ServiceID:4,CustomRate:30000},{FreelancerID:1,ServiceID:1,CustomRate:45000},{FreelancerID:1,ServiceID:2,CustomRate:22000}],
        // Presentation-only activity feed, not columns on any of the seven tables.
        activity: ["Updated Predictive Modeling proficiency","Added Chatbot Development service","Updated hourly rate","Added OpenCV skill"],
        notice: ""
    });
    let state = fresh();
    let storageAvailable = true;
    try {
        const saved = JSON.parse(sessionStorage.getItem(key) || "null");
        if (saved && saved.profile && saved.account && Array.isArray(saved.skills) && Array.isArray(saved.services) && Array.isArray(saved.activity)) state = saved;
    } catch { storageAvailable = false; }
    const $ = id => document.getElementById(id);
    const escape = value => String(value ?? "").replace(/[&<>"']/g, c => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
    const money = value => "LKR " + Number(value).toLocaleString("en-LK",{minimumFractionDigits:2,maximumFractionDigits:2});
    const url = (name, id) => base + "/" + name + (id === undefined ? "" : "?id=" + encodeURIComponent(id));
    const feedback = (message, error = false) => {
        const box = $("demo-feedback");
        box.textContent = message; box.className = "alert " + (error ? "alert-warning" : "alert-success"); box.hidden = false;
    };
    function save() {
        try { sessionStorage.setItem(key, JSON.stringify(state)); return true; }
        catch { storageAvailable = false; feedback("Browser storage is unavailable. This preview cannot carry changes between pages.", true); return false; }
    }
    function commit(message, target) {
        state.activity.unshift(message);
        state.activity = state.activity.slice(0, 5);
        state.notice = message + " — demo only.";
        if (save()) location.assign(url(target));
    }
    function renderProfile() {
        document.querySelectorAll("[data-profile]").forEach(el => {
            const name = el.dataset.profile;
            el.textContent = name === "HourlyRate" ? money(state.profile[name]) + " / hour" :
                name === "JoinDate" ? new Date(state.profile[name] + "T00:00:00").toLocaleDateString("en-GB",{month:"long",year:"numeric"}) :
                state.profile[name] || "Not provided";
        });
        document.querySelectorAll("[data-account]").forEach(el => el.textContent = state.account[el.dataset.account]);
        document.querySelectorAll("[data-avatar]").forEach(el => el.textContent = (state.profile.FirstName.charAt(0) + state.profile.LastName.charAt(0)).toUpperCase());
        document.querySelectorAll("[data-count]").forEach(el => el.textContent = state[el.dataset.count].length);
    }
    function empty(kind) {
        return '<div class="freelancer-empty-state"><h2>No ' + kind.toLowerCase() + ' yet</h2><p>Add your first ' + (kind === "Skills" ? "skill to share your expertise." : "service to showcase what you offer.") + '</p><a class="btn btn-primary" href="' + url("Add" + kind.slice(0,-1)) + '">Add ' + kind.slice(0,-1).toLowerCase() + '</a></div>';
    }
    function renderSkills(target, actions) {
        if (!$(target)) return;
        $(target).innerHTML = state.skills.length ? state.skills.map(item => {
            const skill = skillCatalog.find(s => s.SkillID === item.SkillID);
            if (!skill) return "";
            return '<article class="freelancer-skill-card"><div class="freelancer-card-icon" aria-hidden="true">AI</div><p class="freelancer-category">' + escape(categories[skill.CategoryID]) + '</p><h3>' + escape(skill.SkillName) + '</h3><p><span class="freelancer-chip freelancer-level-' + escape(item.ProficiencyLevel) + '">' + escape(item.ProficiencyLevel) + '</span></p><p>' + escape(item.YearsExperience) + ' ' + (item.YearsExperience === 1 ? "year" : "years") + ' of experience</p>' +
                (actions ? '<div class="freelancer-actions"><a class="btn btn-outline-primary" aria-label="Edit ' + escape(skill.SkillName) + '" href="' + url("EditSkill", item.SkillID) + '">Edit</a><button class="btn btn-outline-danger" type="button" data-remove="skills" data-id="' + item.SkillID + '" aria-label="Remove ' + escape(skill.SkillName) + '">Remove</button></div>' : "") + '</article>';
        }).join("") : empty("Skills");
    }
    function renderServices(target, actions) {
        if (!$(target)) return;
        $(target).innerHTML = state.services.length ? state.services.map(item => {
            const service = serviceCatalog.find(s => s.ServiceID === item.ServiceID);
            if (!service) return "";
            return '<article class="freelancer-service-card"><div class="freelancer-card-icon" aria-hidden="true">✦</div><p class="freelancer-category">' + escape(categories[service.CategoryID]) + '</p><h3>' + escape(service.ServiceName) + '</h3><p>' + escape(service.Description) + '</p><div class="freelancer-rate"><div><span>Catalog base price</span><span>' + money(service.BasePrice) + '</span></div><div><span>My rate</span><strong>' + money(item.CustomRate) + '</strong></div></div>' +
                (actions ? '<div class="freelancer-actions"><a class="btn btn-outline-primary" aria-label="Edit rate for ' + escape(service.ServiceName) + '" href="' + url("EditService",item.ServiceID) + '">Edit rate</a><button class="btn btn-outline-danger" type="button" data-remove="services" data-id="' + item.ServiceID + '" aria-label="Remove ' + escape(service.ServiceName) + '">Remove</button></div>' : "") + '</article>';
        }).join("") : empty("Services");
    }
    function render() {
        renderProfile();
        renderSkills("skills-list",true); renderSkills("profile-skills",false);
        renderServices("services-list",true); renderServices("profile-services",false);
        if ($("activity-list")) $("activity-list").innerHTML = state.activity.map(a => "<li>" + escape(a) + "<small>Demo activity</small></li>").join("");
    }
    render();
    if (state.notice) { feedback(state.notice); state.notice = ""; save(); }
    if (!storageAvailable) feedback("Browser storage is unavailable. Enable it to keep demo changes while navigating.",true);

    // Bootstrap supplies focus trapping, Escape dismissal and keyboard behavior.
    let pendingAction;
    let returnFocus;
    const modalElement = $("confirm-modal");
    const modal = new bootstrap.Modal(modalElement);
    function confirm(title, description, action, label, trigger) {
        $("confirm-title").textContent = title;
        $("confirm-description").textContent = description;
        $("confirm-action").textContent = label;
        pendingAction = action; returnFocus = trigger;
        modal.show();
    }
    modalElement.addEventListener("shown.bs.modal", () => modalElement.querySelector('[data-bs-dismiss="modal"]').focus());
    modalElement.addEventListener("hidden.bs.modal", () => {
        if (returnFocus?.isConnected) returnFocus.focus();
        else { const heading = root.querySelector("h1"); heading?.setAttribute("tabindex","-1"); heading?.focus(); }
        pendingAction = null;
    });
    $("confirm-action").addEventListener("click", () => { if (pendingAction) pendingAction(); modal.hide(); });
    root.addEventListener("click", e => {
        const button = e.target.closest("[data-remove]");
        if (!button) return;
        const kind = button.dataset.remove, id = Number(button.dataset.id), skill = kind === "skills";
        const catalog = (skill ? skillCatalog : serviceCatalog).find(x => x[skill ? "SkillID" : "ServiceID"] === id);
        const name = catalog[skill ? "SkillName" : "ServiceName"];
        confirm("Remove " + (skill ? "skill" : "service") + "?", 'Remove "' + name + '" from your demo profile? You can add it again later. The shared catalog stays unchanged.', () => {
            state[kind] = state[kind].filter(x => x[skill ? "SkillID" : "ServiceID"] !== id);
            state.activity.unshift("Removed " + name);
            state.activity = state.activity.slice(0,5);
            const persisted = save(); render();
            if (persisted) feedback(name + " removed from your demo profile.");
        }, "Remove", button);
    });
    $("reset-demo").addEventListener("click", e => confirm("Reset demo workspace?", "Restore the original sample profile, four skills and three services? Your changes in this demo tab will be cleared.", () => {
        state = fresh(); if (save()) location.assign(base);
    }, "Reset demo", e.currentTarget));

    function validate(form) {
        form.querySelectorAll('input[type="text"][required]').forEach(input => input.setCustomValidity(input.value.trim() ? "" : "Please enter a value."));
        form.classList.add("was-validated");
        if (!form.checkValidity()) { form.querySelector(":invalid")?.focus(); return false; }
        return true;
    }
    const profileForm = $("profile-form");
    if (profileForm) {
        const fields = ["FirstName","LastName","Phone","Country","HourlyRate","Bio"];
        fields.forEach(name => $(name).value = state.profile[name] ?? "");
        const count = () => $("bio-count").textContent = $("Bio").value.length + " / 500";
        $("Bio").addEventListener("input",count); count();
        profileForm.addEventListener("input", e => e.target.setCustomValidity?.(""));
        profileForm.addEventListener("submit", e => {
            e.preventDefault();
            if (!validate(profileForm)) return;
            fields.forEach(name => state.profile[name] = name === "HourlyRate" ? Number($(name).value) : $(name).value.trim());
            commit("Profile updated","Profile");
        });
    }
    const skillForm = $("skill-form"), serviceForm = $("service-form"), form = skillForm || serviceForm;
    if (form) {
        const isSkill = !!skillForm, kind = isSkill ? "skills" : "services", idName = isSkill ? "SkillID" : "ServiceID";
        const catalog = isSkill ? skillCatalog : serviceCatalog;
        const edit = form.dataset.edit === "true";
        const query = new URLSearchParams(location.search);
        let id = query.has("id") ? Number(query.get("id")) : state[kind][0]?.[idName];
        function details(selected) {
            if ($("catalog-name")) $("catalog-name").textContent = selected?.[isSkill ? "SkillName" : "ServiceName"] || "";
            $("catalog-category").textContent = selected ? categories[selected.CategoryID] : "Select an item to view its category.";
            if (!isSkill) {
                $("catalog-description").textContent = selected?.Description || "";
                $("catalog-price").textContent = selected ? money(selected.BasePrice) : "—";
            }
        }
        if (edit) {
            const item = state[kind].find(x => x[idName] === id);
            const selected = catalog.find(x => x[idName] === id);
            if (!item || !selected) { $("missing-record").hidden = false; $("editor-fields").disabled = true; }
            else {
                details(selected);
                if (isSkill) { $("ProficiencyLevel").value = item.ProficiencyLevel; $("YearsExperience").value = item.YearsExperience; }
                else $("CustomRate").value = item.CustomRate;
            }
        } else {
            const select = $(idName);
            catalog.forEach(item => {
                const option = new Option(item[isSkill ? "SkillName" : "ServiceName"],item[idName]);
                option.disabled = state[kind].some(x => x[idName] === item[idName]);
                if (option.disabled) option.text += " (already added)";
                select.add(option);
            });
            select.addEventListener("change", () => { select.setCustomValidity(""); details(catalog.find(x => x[idName] === Number(select.value))); });
            if (isSkill) $("YearsExperience").value = 0;
            if (catalog.every(item => state[kind].some(x => x[idName] === item[idName]))) {
                feedback("You have added every available " + (isSkill ? "skill" : "service") + ". Manage your existing selections from the list.",true);
                form.querySelector('[type="submit"]').disabled = true;
            }
        }
        form.addEventListener("submit", e => {
            e.preventDefault();
            if ($("editor-fields").disabled) return;
            if (!edit) {
                id = Number($(idName).value);
                $(idName).setCustomValidity(catalog.some(x => x[idName] === id) && !state[kind].some(x => x[idName] === id) ? "" : "Choose an available catalog item.");
            }
            if (isSkill) $("ProficiencyLevel").setCustomValidity(levels.includes($("ProficiencyLevel").value) ? "" : "Choose a valid level.");
            if (!validate(form)) return;
            const item = {FreelancerID:state.profile.FreelancerID,[idName]:id};
            if (isSkill) { item.ProficiencyLevel = $("ProficiencyLevel").value; item.YearsExperience = Number($("YearsExperience").value); }
            else item.CustomRate = Number($("CustomRate").value);
            if (edit) state[kind] = state[kind].map(x => x[idName] === id ? item : x);
            else state[kind].push(item);
            commit((edit ? "Updated " : "Added ") + catalog.find(x => x[idName] === id)[isSkill ? "SkillName" : "ServiceName"],isSkill ? "Skills" : "Services");
        });
    }
})();
