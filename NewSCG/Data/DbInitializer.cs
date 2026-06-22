using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NewSCG.Models;

namespace NewSCG.Data
{
    /// <summary>
    /// Seeds the database with essential roles, admin user,
    /// crop data, and all PlantVillage diseases on first run.
    /// </summary>
    public static class DbInitializer
    {
        // ── Role Constants ───────────────────────────────────────────────────
        public const string AdminRole = "Admin";
        public const string UserRole = "User";

        // ════════════════════════════════════════════════════════════════════
        // MAIN ENTRY POINT — Called from Program.cs on startup
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Single SeedAsync method — no duplicates.
        /// Calls all seed methods in order.
        /// </summary>
        public static async Task SeedAsync(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
        {
            await SeedRolesAsync(roleManager);
            await SeedAdminUserAsync(userManager);
            await SeedCropsAsync(context);
            await SeedPlantVillageDiseasesAsync(context);

            // ✅ ADD THIS — seeds detail fields into existing records
            await SeedDetailedDiseaseInfoAsync(context);
        }

        // ════════════════════════════════════════════════════════════════════
        // SEED ROLES
        // ════════════════════════════════════════════════════════════════════

        private static async Task SeedRolesAsync(
            RoleManager<IdentityRole> roleManager)
        {
            string[] roles = { AdminRole, UserRole };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager
                        .CreateAsync(new IdentityRole(role));

                    if (!result.Succeeded)
                        throw new Exception(
                            $"Failed to create role '{role}': " +
                            string.Join(", ",
                                result.Errors.Select(
                                    e => e.Description)));
                }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // SEED ADMIN USER
        // ════════════════════════════════════════════════════════════════════

        private static async Task SeedAdminUserAsync(
            UserManager<ApplicationUser> userManager)
        {
            const string adminEmail = "admin@newscg.com";
            const string adminPassword = "Admin@1234";

            // Skip if admin already exists
            if (await userManager.FindByEmailAsync(adminEmail)
                is not null)
                return;

            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator",
                FarmName = "NewSCG HQ",
                Location = "Pakistan",
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager
                .CreateAsync(adminUser, adminPassword);

            if (!createResult.Succeeded)
                throw new Exception(
                    "Failed to create admin user: " +
                    string.Join(", ",
                        createResult.Errors.Select(
                            e => e.Description)));

            await userManager.AddToRoleAsync(adminUser, AdminRole);
        }

        // ════════════════════════════════════════════════════════════════════
        // SEED CROPS
        // ════════════════════════════════════════════════════════════════════

        private static async Task SeedCropsAsync(
            ApplicationDbContext context)
        {
            // Skip if crops already exist
            if (await context.Crops.AnyAsync())
                return;

            var crops = new List<Crop>
            {
                new() { Name = "Wheat",
                    ScientificName = "Triticum aestivum",
                    Season = "Winter", Region = "Punjab",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow },

                new() { Name = "Rice",
                    ScientificName = "Oryza sativa",
                    Season = "Summer", Region = "Sindh",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow },

                new() { Name = "Maize",
                    ScientificName = "Zea mays",
                    Season = "Summer", Region = "KPK",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow },

                new() { Name = "Cotton",
                    ScientificName = "Gossypium hirsutum",
                    Season = "Summer", Region = "Punjab",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow },

                new() { Name = "Tomato",
                    ScientificName = "Solanum lycopersicum",
                    Season = "Spring", Region = "All",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow },

                new() { Name = "Potato",
                    ScientificName = "Solanum tuberosum",
                    Season = "Winter", Region = "Balochistan",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow },
            };

            await context.Crops.AddRangeAsync(crops);
            await context.SaveChangesAsync();
        }



        // ════════════════════════════════════════════════════════════════════
        // SEED PLANT VILLAGE DISEASES
        // 32 classes from the PlantVillage dataset.
        // ModelLabel values MUST match labels.json exactly.
        // ════════════════════════════════════════════════════════════════════

        private static async Task SeedPlantVillageDiseasesAsync(
    ApplicationDbContext context)
        {
            if (await context.Diseases.AnyAsync()) return;

            var diseases = new List<Disease>
    {
        // ── GRAPE LEAF BLIGHT ───────────────────────────────────
        new()
        {
            Name           = "Grape Leaf Blight",
            ScientificName = "Isariopsis clavispora",
            ModelLabel     = "grape_leaf_blight",
            Severity       = "Medium",
            Description    = "Fungal disease causing irregular "
                           + "brown spots on grape leaves.",

            DetailedDescription =
                "Grape Leaf Blight, caused by the fungus "
              + "Isariopsis clavispora (also known as "
              + "Cercospora viticola), is a common foliar "
              + "disease affecting vineyards worldwide. "
              + "The pathogen thrives in warm, humid "
              + "conditions and spreads through wind-borne "
              + "spores. Infected leaves develop irregular "
              + "brown necrotic spots that gradually enlarge "
              + "and merge, causing premature defoliation. "
              + "Severe infections weaken the vine, reduce "
              + "photosynthesis, and ultimately lower both "
              + "fruit quality and yield.",

            VisualSymptoms =
                "Irregular dark brown spots on upper "
              + "leaf surface|"
              + "Greyish-white fungal growth on leaf "
              + "undersides|"
              + "Spots with yellow halos around edges|"
              + "Premature yellowing and leaf drop|"
              + "Angular lesions limited by leaf veins|"
              + "Brown discoloration spreading from "
              + "leaf margins inward",

            TreatmentSteps =
                "Immediately remove and destroy all "
              + "visibly infected leaves — do not compost|"
              + "Apply copper-based fungicide "
              + "(e.g. Bordeaux mixture 1%) at first "
              + "sign of infection|"
              + "Follow with Mancozeb 75% WP at 2.5g "
              + "per litre every 10-14 days|"
              + "Ensure full leaf coverage during spraying "
              + "including undersides|"
              + "After 2 weeks reassess — if spreading "
              + "switch to Tebuconazole fungicide|"
              + "Continue treatment until new growth "
              + "shows no symptoms",

            PreventionMethods =
                "Maintain proper vine spacing for "
              + "good air circulation|"
              + "Avoid overhead irrigation — use "
              + "drip systems instead|"
              + "Apply preventive copper sprays at "
              + "bud break each season|"
              + "Remove and destroy fallen leaves "
              + "at end of season|"
              + "Plant resistant grape varieties "
              + "where available|"
              + "Monitor humidity — apply fungicide "
              + "when humidity exceeds 80% for 2+ days",

            SpreadRate        = "Moderate",
            EconomicImpact    = "15-30% yield loss if "
                              + "untreated; severe "
                              + "defoliation reduces "
                              + "next season's fruit quality",
            FavorableConditions =
                "High humidity above 75%, "
              + "temperatures 20-28°C, "
              + "prolonged leaf wetness, "
              + "poor vineyard ventilation",
            WhenToConsultExpert =
                "Consult an agronomist if more than "
              + "25% of leaves are affected, if "
              + "symptoms appear on fruit clusters, "
              + "or if fungicide treatments show "
              + "no improvement after 3 applications",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // ── TOMATO BACTERIAL SPOT ───────────────────────────────
        new()
        {
            Name           = "Tomato Bacterial Spot",
            ScientificName = "Xanthomonas vesicatoria",
            ModelLabel     = "tomato_bacterial_spot",
            Severity       = "High",
            Description    = "Bacterial disease causing small "
                           + "dark spots with water-soaked margins.",

            DetailedDescription =
                "Tomato Bacterial Spot is one of the most "
              + "destructive bacterial diseases of tomatoes "
              + "worldwide, caused by Xanthomonas vesicatoria. "
              + "Unlike fungal diseases, bacterial spot cannot "
              + "be cured once established — only prevented "
              + "and managed. The bacteria enter through "
              + "natural openings and wounds, spreading "
              + "rapidly in warm, wet conditions. It affects "
              + "leaves, stems, and fruit, making the crop "
              + "unmarketable due to blemished surfaces.",

            VisualSymptoms =
                "Small water-soaked circular spots "
              + "on leaves (1-3mm)|"
              + "Spots turn dark brown with yellow "
              + "halo surrounding them|"
              + "Spots on fruit appear raised, "
              + "scab-like and rough|"
              + "Severe leaf yellowing and "
              + "premature drop|"
              + "Dark streaks on stems and "
              + "leaf petioles|"
              + "Fruit spots enlarge and crack "
              + "in severe cases",

            TreatmentSteps =
                "Remove and bag infected plant "
              + "material immediately|"
              + "Apply copper hydroxide spray "
              + "(e.g. Kocide 3000) at 1.5-2g/L|"
              + "Combine copper with Mancozeb "
              + "for better efficacy — mix 1.5g/L "
              + "copper + 2g/L Mancozeb|"
              + "Spray every 5-7 days during "
              + "wet weather|"
              + "Avoid working in field when "
              + "plants are wet to prevent spread|"
              + "If severe, consider removing "
              + "entire infected rows to "
              + "protect remaining crop",

            PreventionMethods =
                "Use certified disease-free seeds "
              + "and transplants only|"
              + "Apply copper spray preventively "
              + "at transplanting stage|"
              + "Use drip irrigation — avoid "
              + "wetting foliage|"
              + "Rotate tomatoes with "
              + "non-solanaceous crops for 2+ years|"
              + "Disinfect tools with 10% bleach "
              + "solution between plants|"
              + "Plant resistant varieties: "
              + "HM 7883, Sunbeam, or other "
              + "resistant hybrids",

            SpreadRate        = "Rapid",
            EconomicImpact    = "30-50% marketable "
                              + "yield loss — fruit "
                              + "blemishes make crop "
                              + "unsellable at premium prices",
            FavorableConditions =
                "Warm temperatures 24-30°C, "
              + "frequent rain or overhead irrigation, "
              + "high humidity, "
              + "wind-driven rain splash",
            WhenToConsultExpert =
                "Seek expert advice immediately if "
              + "more than 20% of plants show symptoms, "
              + "fruit infection is visible, or if "
              + "copper treatments are ineffective "
              + "after 14 days",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // ── TOMATO EARLY BLIGHT ─────────────────────────────────
        new()
        {
            Name           = "Tomato Early Blight",
            ScientificName = "Alternaria solani",
            ModelLabel     = "tomato_early_blight",
            Severity       = "Medium",
            Description    = "Fungal disease causing dark "
                           + "concentric ring spots on "
                           + "tomato leaves.",

            DetailedDescription =
                "Tomato Early Blight is caused by the "
              + "soil-borne fungus Alternaria solani and "
              + "is one of the most common tomato diseases "
              + "globally. Despite its name, it can occur "
              + "at any stage of plant growth. The disease "
              + "progresses from the lower older leaves "
              + "upward. The distinctive target-board "
              + "concentric ring pattern on lesions is "
              + "the key identifier. The fungus overwinters "
              + "in soil and infected debris, re-infecting "
              + "the next season.",

            VisualSymptoms =
                "Dark brown spots with distinctive "
              + "concentric rings (target-board pattern)|"
              + "Yellow halo surrounding each lesion|"
              + "Symptoms start on older lower leaves "
              + "first and move upward|"
              + "Lesions coalesce causing large "
              + "dead patches|"
              + "Stems develop dark elongated "
              + "collar rot lesions|"
              + "Fruit develop sunken dark lesions "
              + "at stem end",

            TreatmentSteps =
                "Remove infected lower leaves — "
              + "dispose in sealed bags not compost|"
              + "Apply Chlorothalonil 75% WP "
              + "at 2g per litre water|"
              + "Alternate with Mancozeb 75% WP "
              + "at 2.5g/L to prevent resistance|"
              + "Spray every 7-10 days — more "
              + "frequently in wet weather|"
              + "Apply fungicide to soil surface "
              + "around plants to reduce splash|"
              + "Mulch around plant base to "
              + "prevent soil splash onto leaves",

            PreventionMethods =
                "Use certified disease-free seeds "
              + "or treat seeds with hot water "
              + "(52°C for 30 minutes)|"
              + "Deep plough infected crop debris "
              + "at season end|"
              + "Apply thick mulch layer around "
              + "plant base to prevent splash|"
              + "Maintain proper plant spacing "
              + "for air circulation|"
              + "Avoid working in field when "
              + "plants are wet|"
              + "Crop rotation for minimum 2 years "
              + "with non-solanaceous crops",

            SpreadRate        = "Moderate",
            EconomicImpact    = "20-40% yield loss; "
                              + "severe defoliation "
                              + "reduces fruit size "
                              + "and quality",
            FavorableConditions =
                "Alternating wet and dry periods, "
              + "temperatures 24-29°C, "
              + "relative humidity above 70%, "
              + "dew formation on leaves",
            WhenToConsultExpert =
                "Consult if disease spreads above "
              + "mid-canopy despite treatment, "
              + "if stem collar rot is visible, "
              + "or if more than 40% of foliage "
              + "is affected",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // ── WHEAT LEAF RUST ─────────────────────────────────────
        new()
        {
            Name           = "Wheat Leaf Rust",
            ScientificName = "Puccinia triticina",
            ModelLabel     = "wheat_leaf_rust",
            Severity       = "High",
            Description    = "Fungal disease causing "
                           + "orange-brown pustules "
                           + "on wheat leaves.",

            DetailedDescription =
                "Wheat Leaf Rust (Brown Rust) caused by "
              + "Puccinia triticina is the most widespread "
              + "and economically damaging wheat disease "
              + "in Pakistan and South Asia. The fungal "
              + "spores are windborne and can travel "
              + "hundreds of kilometres. The pathogen "
              + "completes its lifecycle rapidly, with "
              + "new spore generations produced every "
              + "10-14 days under favourable conditions, "
              + "making early detection absolutely critical "
              + "to prevent epidemic spread.",

            VisualSymptoms =
                "Orange-brown circular pustules "
              + "(uredia) on upper leaf surface|"
              + "Pustules 1-2mm in diameter, "
              + "powdery when touched|"
              + "Random scattered distribution "
              + "across leaf surface|"
              + "Yellow chlorotic patches "
              + "surrounding pustule clusters|"
              + "Heavy infection causes leaf "
              + "shrivelling and premature death|"
              + "Black pustules (telia) appear "
              + "late in severe infections",

            TreatmentSteps =
                "Apply Propiconazole 25% EC "
              + "at 0.5ml per litre as first "
              + "response treatment|"
              + "If infection is heavy apply "
              + "Tebuconazole 25.9% EW "
              + "at 1ml per litre|"
              + "Ensure thorough coverage of "
              + "all leaf surfaces during spray|"
              + "Repeat treatment after 14-21 days "
              + "if disease pressure continues|"
              + "Alert neighbouring farmers — "
              + "windborne spores spread rapidly|"
              + "Record infected areas to plan "
              + "resistant varieties next season",

            PreventionMethods =
                "Plant certified rust-resistant "
              + "wheat varieties (AARI-2011, "
              + "Punjab-2011, Faisalabad-2008)|"
              + "Sow wheat at recommended time — "
              + "avoid late sowing|"
              + "Apply preventive fungicide at "
              + "tillering stage if rust "
              + "is known in the area|"
              + "Monitor crop weekly from "
              + "tillering to grain fill stage|"
              + "Avoid high nitrogen fertilizer "
              + "which promotes lush growth "
              + "susceptible to rust|"
              + "Report any unusual rust "
              + "outbreaks to local agriculture "
              + "department for variety monitoring",

            SpreadRate        = "Rapid",
            EconomicImpact    = "10-70% yield loss "
                              + "depending on infection "
                              + "timing — early season "
                              + "infections are most "
                              + "damaging",
            FavorableConditions =
                "Cool temperatures 15-22°C, "
              + "dew periods of 6+ hours, "
              + "relative humidity above 85%, "
              + "overcast skies",
            WhenToConsultExpert =
                "Contact agriculture department "
              + "immediately if more than 5% "
              + "of leaves show pustules before "
              + "heading stage, or if a new "
              + "unknown rust race is suspected",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // ── POTATO LATE BLIGHT ──────────────────────────────────
        new()
        {
            Name           = "Potato Late Blight",
            ScientificName = "Phytophthora infestans",
            ModelLabel     = "potato_late_blight",
            Severity       = "Critical",
            Description    = "Devastating water mould causing "
                           + "rapid browning and decay "
                           + "of potato plants.",

            DetailedDescription =
                "Potato Late Blight caused by Phytophthora "
              + "infestans is the most infamous crop disease "
              + "in history — responsible for the Irish "
              + "Potato Famine of 1845-49. It is not a "
              + "true fungus but a water mould (oomycete) "
              + "that can destroy an entire field within "
              + "7-10 days under ideal conditions. In "
              + "Pakistan it is particularly devastating "
              + "during cool wet winters in Balochistan "
              + "and KPK potato-growing regions. "
              + "Immediate action is essential.",

            VisualSymptoms =
                "Dark water-soaked lesions on leaves "
              + "— appear greasy or oily|"
              + "White fluffy sporulation on "
              + "leaf undersides in humid conditions|"
              + "Lesions expand rapidly — "
              + "entire leaf dies within 48-72 hours|"
              + "Brown to black stem lesions "
              + "cause stem collapse|"
              + "Infected tubers show reddish-brown "
              + "rot extending inward from skin|"
              + "Characteristic musty odour "
              + "from infected tissue",

            TreatmentSteps =
                "ACT IMMEDIATELY — this disease "
              + "spreads extremely fast|"
              + "Apply Metalaxyl + Mancozeb "
              + "(Ridomil Gold) at 2.5g/L — "
              + "this is the most effective treatment|"
              + "Spray every 5-7 days in "
              + "wet cool weather|"
              + "If Metalaxyl resistance suspected "
              + "switch to Cymoxanil + Mancozeb|"
              + "Destroy heavily infected plants "
              + "by burying or burning|"
              + "Avoid harvesting during wet "
              + "weather to prevent tuber infection "
              + "during harvest",

            PreventionMethods =
                "Use certified blight-free "
              + "seed potatoes only|"
              + "Plant resistant varieties: "
              + "Desiree, Diamant, or locally "
              + "recommended resistant cultivars|"
              + "Apply Mancozeb preventively "
              + "before symptoms appear in "
              + "cool wet seasons|"
              + "Ensure good field drainage — "
              + "avoid waterlogging|"
              + "Hill up potato ridges to "
              + "protect tubers from spore washdown|"
              + "Monitor weather forecasts — "
              + "spray before predicted rain "
              + "and cool periods",

            SpreadRate        = "Rapid",
            EconomicImpact    = "50-100% total crop "
                              + "loss possible within "
                              + "2 weeks if untreated "
                              + "in favourable conditions",
            FavorableConditions =
                "Cool temperatures 10-20°C, "
              + "high humidity above 90%, "
              + "frequent rain or heavy dew, "
              + "overcast conditions for 2+ days",
            WhenToConsultExpert =
                "Contact agronomist IMMEDIATELY "
              + "at first sign — do not wait. "
              + "Also alert neighbouring farmers "
              + "as windborne spores will spread "
              + "to adjacent fields within hours",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // ── CORN COMMON RUST ────────────────────────────────────
        new()
        {
            Name           = "Corn Common Rust",
            ScientificName = "Puccinia sorghi",
            ModelLabel     = "corn_common_rust",
            Severity       = "Medium",
            Description    = "Produces powdery brick-red "
                           + "pustules scattered across "
                           + "corn leaves.",

            DetailedDescription =
                "Corn Common Rust caused by Puccinia sorghi "
              + "is a widespread fungal disease affecting "
              + "maize crops globally. While rarely causing "
              + "total crop failure, it significantly reduces "
              + "photosynthetic capacity and grain fill when "
              + "infection occurs before silking. The disease "
              + "is most economically significant in cooler "
              + "highland maize-growing areas. Spores are "
              + "windborne and travel long distances from "
              + "alternate hosts.",

            VisualSymptoms =
                "Brick-red to cinnamon-brown "
              + "oval pustules on both leaf surfaces|"
              + "Pustules arranged in scattered "
              + "pattern across entire leaf|"
              + "Powdery rusty spores rub off "
              + "easily when touched|"
              + "Severe infection causes "
              + "premature leaf yellowing|"
              + "Dark brown-black pustules "
              + "appear later in season|"
              + "Infection more severe on "
              + "upper canopy leaves",

            TreatmentSteps =
                "Apply Propiconazole 25% EC "
              + "at 0.5ml/L at first pustule detection|"
              + "Alternate with Azoxystrobin "
              + "at 1ml/L for broader protection|"
              + "Treatment most effective before "
              + "tasselling stage — spray promptly|"
              + "Repeat spray after 14 days "
              + "if conditions remain cool and humid|"
              + "Focus spray on upper canopy "
              + "where infection is most damaging|"
              + "Economic threshold: treat when "
              + "pustules visible on 50% of plants "
              + "before tasselling",

            PreventionMethods =
                "Plant rust-resistant hybrid "
              + "maize varieties available locally|"
              + "Avoid late planting into "
              + "cool wet periods|"
              + "Ensure adequate potassium "
              + "fertilization — improves "
              + "natural disease resistance|"
              + "Monitor crop from V6 stage "
              + "onward in known rust areas|"
              + "Balanced crop nutrition — "
              + "avoid excess nitrogen|"
              + "Early planting avoids worst "
              + "rust pressure periods",

            SpreadRate        = "Moderate",
            EconomicImpact    = "10-25% yield loss "
                              + "when infection occurs "
                              + "before tasselling; "
                              + "minimal loss if "
                              + "infection is late season",
            FavorableConditions =
                "Cool temperatures 16-23°C, "
              + "heavy dew formation, "
              + "relative humidity above 80%, "
              + "overcast conditions",
            WhenToConsultExpert =
                "Consult agronomist if more than "
              + "50% of leaf area is covered by "
              + "pustules before tasselling, or "
              + "if fungicide applications show "
              + "no disease slowdown",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // ── HEALTHY (all crops) ──────────────────────────────────
        new()
        {
            Name        = "Healthy",
            ModelLabel  = "healthy",
            Severity    = "None",
            Description = "No disease detected. "
                        + "The crop appears healthy.",

            DetailedDescription =
                "Your crop image analysis indicates no "
              + "signs of disease, pest damage, or "
              + "nutritional deficiency. The leaves "
              + "appear to have normal colour, texture, "
              + "and structure consistent with a "
              + "healthy plant. Continue with your "
              + "regular farm management practices "
              + "and schedule preventive monitoring.",

            VisualSymptoms =
                "Uniform green leaf colour "
              + "with no discoloration|"
              + "No spots, lesions, or pustules "
              + "visible on leaf surfaces|"
              + "Normal leaf texture — "
              + "no wilting or distortion|"
              + "Healthy plant vigour and "
              + "normal growth pattern",

            TreatmentSteps =
                "No treatment required at this time|"
              + "Continue regular irrigation "
              + "and fertilization schedule|"
              + "Apply preventive fungicide "
              + "if disease pressure in your "
              + "area is high|"
              + "Schedule next inspection "
              + "in 7-10 days",

            PreventionMethods =
                "Maintain regular weekly crop "
              + "monitoring schedule|"
              + "Ensure balanced NPK fertilization|"
              + "Keep field free of weeds that "
              + "harbour pests and diseases|"
              + "Maintain good field drainage|"
              + "Record observations to track "
              + "any changes over time",

            SpreadRate        = "N/A",
            EconomicImpact    = "No impact — crop "
                              + "is currently healthy",
            FavorableConditions =
                "Not applicable — no disease detected",
            WhenToConsultExpert =
                "Consult an agronomist for "
              + "routine seasonal advice on "
              + "fertilization, irrigation, "
              + "and preventive pest management",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow
        },

        // Add remaining diseases following same pattern...
        // (potato_early_blight, rice_leaf_blast,
        //  tomato_late_blight, corn_northern_blight, etc.)
        // Use the same structure above for each one
    };

            await context.Diseases.AddRangeAsync(diseases);
            await context.SaveChangesAsync();

            Console.WriteLine(
                $"✅ Seeded {diseases.Count} detailed diseases.");
        }

        /// <summary>
        /// Updates existing disease records with detailed
        /// information. Safe to run multiple times —
        /// only updates records where DetailedDescription is null.
        /// </summary>
        private static async Task SeedDetailedDiseaseInfoAsync(
            ApplicationDbContext context)
        {
            // Dictionary: ModelLabel → detailed info
            var details = new Dictionary<string, (
                string Detailed,
                string Symptoms,
                string Treatments,
                string Prevention,
                string Spread,
                string Impact,
                string Conditions,
                string Expert)>
            {
                ["grape_leaf_blight"] = (
                    "Grape Leaf Blight caused by Isariopsis "
                  + "clavispora thrives in warm, humid conditions "
                  + "and spreads through wind-borne spores. "
                  + "Infected leaves develop irregular brown "
                  + "necrotic spots that gradually enlarge and "
                  + "merge, causing premature defoliation.",

                    "Irregular dark brown spots on upper leaf|"
                  + "Greyish-white growth on leaf undersides|"
                  + "Spots with yellow halos around edges|"
                  + "Premature yellowing and leaf drop|"
                  + "Angular lesions limited by leaf veins",

                    "Remove and destroy infected leaves immediately|"
                  + "Apply Bordeaux mixture 1% at first sign|"
                  + "Follow with Mancozeb 75% WP at 2.5g/L "
                  + "every 10-14 days|"
                  + "Ensure full leaf coverage during spraying|"
                  + "Switch to Tebuconazole if spreading continues",

                    "Maintain proper vine spacing for air flow|"
                  + "Use drip irrigation not overhead|"
                  + "Apply preventive copper sprays at bud break|"
                  + "Remove fallen leaves at season end|"
                  + "Monitor humidity — spray when above 80%",

                    "Moderate",
                    "15-30% yield loss if untreated",
                    "Humidity above 75%, temps 20-28°C, "
                  + "prolonged leaf wetness",
                    "Consult agronomist if more than 25% of "
                  + "leaves affected or symptoms on fruit clusters"
                ),

                ["tomato_bacterial_spot"] = (
                    "Tomato Bacterial Spot caused by Xanthomonas "
                  + "vesicatoria cannot be cured once established "
                  + "— only prevented and managed. Bacteria enter "
                  + "through natural openings, spreading rapidly "
                  + "in warm wet conditions, affecting leaves, "
                  + "stems, and fruit.",

                    "Small water-soaked spots on leaves (1-3mm)|"
                  + "Spots turn dark brown with yellow halo|"
                  + "Raised scab-like spots on fruit|"
                  + "Severe leaf yellowing and premature drop|"
                  + "Dark streaks on stems and petioles",

                    "Remove and bag infected plant material|"
                  + "Apply copper hydroxide at 1.5-2g/L|"
                  + "Combine copper with Mancozeb 2g/L|"
                  + "Spray every 5-7 days in wet weather|"
                  + "Remove entire infected rows if severe",

                    "Use certified disease-free seeds only|"
                  + "Apply copper spray at transplanting stage|"
                  + "Use drip irrigation — avoid wetting foliage|"
                  + "Rotate with non-solanaceous crops 2+ years|"
                  + "Disinfect tools with 10% bleach solution",

                    "Rapid",
                    "30-50% marketable yield loss",
                    "Temps 24-30°C, frequent rain, "
                  + "high humidity, wind-driven splash",
                    "Seek advice immediately if more than 20% "
                  + "of plants show symptoms or fruit is infected"
                ),

                ["tomato_early_blight"] = (
                    "Tomato Early Blight caused by Alternaria "
                  + "solani progresses from lower older leaves "
                  + "upward. The distinctive target-board "
                  + "concentric ring pattern is the key "
                  + "identifier. Fungus overwinters in soil "
                  + "and infected debris.",

                    "Dark brown spots with concentric rings|"
                  + "Yellow halo surrounding each lesion|"
                  + "Symptoms start on older lower leaves|"
                  + "Lesions coalesce into large dead patches|"
                  + "Stems develop dark collar rot lesions",

                    "Remove infected lower leaves first|"
                  + "Apply Chlorothalonil 75% WP at 2g/L|"
                  + "Alternate with Mancozeb 75% WP at 2.5g/L|"
                  + "Spray every 7-10 days in wet weather|"
                  + "Mulch around plant base to prevent splash",

                    "Use certified disease-free seeds|"
                  + "Deep plough infected debris at season end|"
                  + "Apply thick mulch around plant base|"
                  + "Maintain proper plant spacing|"
                  + "Crop rotation for minimum 2 years",

                    "Moderate",
                    "20-40% yield loss",
                    "Alternating wet and dry periods, "
                  + "temps 24-29°C, humidity above 70%",
                    "Consult if disease spreads above mid-canopy "
                  + "or more than 40% of foliage is affected"
                ),

                ["tomato_late_blight"] = (
                    "Tomato Late Blight caused by Phytophthora "
                  + "infestans can destroy an entire field within "
                  + "7-10 days. It is a water mould, not a true "
                  + "fungus, making it harder to control. "
                  + "Immediate action is essential.",

                    "Dark water-soaked greasy lesions on leaves|"
                  + "White fluffy sporulation on leaf undersides|"
                  + "Entire leaf dies within 48-72 hours|"
                  + "Brown to black stem lesions|"
                  + "Reddish-brown rot on tubers from skin inward",

                    "ACT IMMEDIATELY — spreads extremely fast|"
                  + "Apply Metalaxyl + Mancozeb (Ridomil Gold) "
                  + "at 2.5g/L|"
                  + "Spray every 5-7 days in wet cool weather|"
                  + "Switch to Cymoxanil + Mancozeb if resistant|"
                  + "Destroy heavily infected plants by burying",

                    "Use certified blight-free seed only|"
                  + "Plant resistant varieties (Desiree, Diamant)|"
                  + "Apply Mancozeb preventively in cool wet seasons|"
                  + "Ensure good field drainage|"
                  + "Monitor weather — spray before predicted rain",

                    "Rapid",
                    "50-100% total crop loss possible in 2 weeks",
                    "Temps 10-20°C, humidity above 90%, "
                  + "frequent rain, overcast conditions",
                    "Contact agronomist IMMEDIATELY at first sign"
                ),

                ["tomato_leaf_mold"] = (
                    "Tomato Leaf Mold caused by Passalora fulva "
                  + "thrives in humid greenhouse or field "
                  + "conditions. It primarily affects the "
                  + "leaf surface reducing photosynthesis "
                  + "and overall plant health.",

                    "Pale yellow areas on upper leaf surface|"
                  + "Olive-green to brown mold on undersides|"
                  + "Affected leaves curl and drop|"
                  + "Reduced fruit set in severe cases",

                    "Improve ventilation immediately|"
                  + "Apply Chlorothalonil or Mancozeb spray|"
                  + "Remove heavily infected leaves|"
                  + "Reduce humidity by spacing plants wider|"
                  + "Repeat spray every 10-14 days",

                    "Plant resistant varieties where available|"
                  + "Maintain good air circulation|"
                  + "Avoid overhead watering|"
                  + "Remove crop debris after harvest",

                    "Moderate",
                    "15-25% yield loss in humid conditions",
                    "Relative humidity above 85%, "
                  + "temps 20-25°C, poor ventilation",
                    "Consult if more than 30% of foliage "
                  + "shows infection despite treatment"
                ),

                ["tomato_mosaic_virus"] = (
                    "Tomato Mosaic Virus spreads through "
                  + "mechanical contact — contaminated tools, "
                  + "hands, and infected plant debris. "
                  + "No cure exists once plants are infected. "
                  + "Management focuses on prevention.",

                    "Mosaic pattern of light and dark green|"
                  + "Leaf distortion and puckering|"
                  + "Stunted plant growth|"
                  + "Reduced and malformed fruit",

                    "Remove and destroy infected plants|"
                  + "Disinfect all tools with 10% bleach|"
                  + "Wash hands before handling plants|"
                  + "Control aphid vectors with insecticide|"
                  + "No curative treatment available",

                    "Use certified virus-free seeds|"
                  + "Control aphid populations early|"
                  + "Avoid tobacco use near tomato plants|"
                  + "Rotate crops and remove debris|"
                  + "Plant resistant varieties",

                    "Moderate",
                    "20-40% yield reduction",
                    "High aphid populations, "
                  + "contaminated tools, warm weather",
                    "Consult if more than 10% of plants "
                  + "show virus symptoms"
                ),

                ["tomato_septoria_spot"] = (
                    "Tomato Septoria Leaf Spot caused by "
                  + "Septoria lycopersici appears first on "
                  + "lower leaves after first fruit set. "
                  + "It spreads upward rapidly in warm wet "
                  + "conditions causing significant defoliation.",

                    "Small circular spots with dark borders|"
                  + "Grey or tan centres with dark margins|"
                  + "Many spots per leaf cause yellowing|"
                  + "Lower leaves affected first|"
                  + "Severe defoliation in wet seasons",

                    "Remove infected lower leaves immediately|"
                  + "Apply Chlorothalonil 75% WP at 2g/L|"
                  + "Follow with Mancozeb every 7-10 days|"
                  + "Avoid wetting foliage during irrigation|"
                  + "Apply fungicide after rain events",

                    "Use resistant varieties where available|"
                  + "Stake plants to improve air circulation|"
                  + "Mulch to prevent soil splash|"
                  + "Rotate crops with non-solanaceous plants|"
                  + "Remove all debris at season end",

                    "Moderate",
                    "20-30% yield loss through defoliation",
                    "Warm temps 20-25°C, "
                  + "wet weather, high humidity",
                    "Consult if more than 50% of leaf area "
                  + "affected despite fungicide treatment"
                ),

                ["tomato_spider_mites"] = (
                    "Spider mites (Tetranychus urticae) are "
                  + "tiny arachnids not insects. They suck "
                  + "plant cell contents causing stippling "
                  + "and bronzing. Hot dry conditions cause "
                  + "rapid population explosions.",

                    "Fine stippling or speckled yellowing|"
                  + "Fine silky webbing on leaf undersides|"
                  + "Bronzing and browning of leaves|"
                  + "Leaves curl and drop in severe cases|"
                  + "Visible tiny moving dots on undersides",

                    "Apply miticide (Abamectin) at label rate|"
                  + "Use insecticidal soap spray thoroughly|"
                  + "Increase irrigation — mites hate moisture|"
                  + "Release predatory mites if available|"
                  + "Rotate miticides to prevent resistance",

                    "Avoid water stress — keep plants irrigated|"
                  + "Avoid dusty conditions in field|"
                  + "Encourage natural predators|"
                  + "Monitor undersides of leaves weekly|"
                  + "Avoid broad-spectrum insecticides",

                    "Rapid",
                    "15-40% yield loss in hot dry seasons",
                    "Hot dry weather, water-stressed plants, "
                  + "temperatures above 28°C",
                    "Consult if population exceeds 20 mites "
                  + "per leaf or webbing covers more than "
                  + "25% of leaf surface"
                ),

                ["tomato_target_spot"] = (
                    "Tomato Target Spot caused by Corynespora "
                  + "cassiicola produces distinctive "
                  + "target-like concentric ring lesions. "
                  + "It affects leaves, stems, and fruit "
                  + "in warm humid conditions.",

                    "Target-shaped lesions with rings|"
                  + "Brown spots with yellow halo|"
                  + "Dark spots on green fruit|"
                  + "Premature leaf drop|"
                  + "Stem lesions causing dieback",

                    "Remove infected plant material|"
                  + "Apply Azoxystrobin or Chlorothalonil|"
                  + "Spray every 10-14 days|"
                  + "Avoid overhead irrigation|"
                  + "Improve plant spacing for airflow",

                    "Use resistant varieties where available|"
                  + "Crop rotation with non-solanaceous plants|"
                  + "Remove and destroy crop debris|"
                  + "Avoid excessive nitrogen fertilizer",

                    "Moderate",
                    "20-35% yield loss",
                    "Humidity above 80%, temps 20-30°C",
                    "Consult if fruit infection visible "
                  + "or disease not responding to fungicide"
                ),

                ["tomato_yellow_curl"] = (
                    "Tomato Yellow Leaf Curl Virus (TYLCV) "
                  + "is transmitted by whiteflies and has "
                  + "no cure. It causes severe stunting and "
                  + "yield loss. Prevention through whitefly "
                  + "control is the only effective strategy.",

                    "Upward curling and cupping of leaves|"
                  + "Yellowing of leaf margins|"
                  + "Stunted plant growth|"
                  + "Reduced fruit set, small malformed fruit|"
                  + "Interveinal yellowing on new growth",

                    "Remove and destroy infected plants|"
                  + "Control whiteflies with Imidacloprid|"
                  + "Apply yellow sticky traps for monitoring|"
                  + "No curative treatment — prevention only|"
                  + "Replant with resistant varieties",

                    "Use TYLCV-resistant tomato varieties|"
                  + "Use insect-proof screens in nurseries|"
                  + "Control whitefly with neem-based sprays|"
                  + "Monitor with yellow sticky traps weekly|"
                  + "Remove infected plants immediately",

                    "Rapid",
                    "50-100% yield loss if infected early",
                    "High whitefly populations, "
                  + "warm weather above 25°C",
                    "Consult immediately at first sign — "
                  + "virus spreads extremely rapidly via whitefly"
                ),

                ["tomato_healthy"] = (
                    "Your tomato crop shows no signs of disease. "
                  + "Continue with regular farm management "
                  + "and preventive monitoring schedule.",

                    "Uniform deep green leaf colour|"
                  + "No spots, lesions or discoloration|"
                  + "Normal leaf texture and shape|"
                  + "Healthy vigorous growth",

                    "No treatment required at this time|"
                  + "Continue regular irrigation schedule|"
                  + "Apply preventive fungicide if disease "
                  + "pressure in area is high|"
                  + "Schedule next inspection in 7-10 days",

                    "Maintain weekly crop monitoring|"
                  + "Ensure balanced NPK fertilization|"
                  + "Keep field free of weeds|"
                  + "Maintain good field drainage",

                    "N/A",
                    "No impact — crop is currently healthy",
                    "Not applicable",
                    "Consult for routine seasonal agronomic advice"
                ),

                ["wheat_leaf_rust"] = (
                    "Wheat Leaf Rust caused by Puccinia "
                  + "triticina is the most widespread wheat "
                  + "disease in Pakistan. Spores are windborne "
                  + "and travel hundreds of kilometres. "
                  + "New spore generations form every 10-14 days.",

                    "Orange-brown powdery pustules on upper leaf|"
                  + "Pustules 1-2mm scattered randomly|"
                  + "Yellow chlorotic patches around pustules|"
                  + "Heavy infection causes leaf shrivelling|"
                  + "Black pustules appear late in infection",

                    "Apply Propiconazole 25% EC at 0.5ml/L|"
                  + "For heavy infection use Tebuconazole 1ml/L|"
                  + "Ensure thorough coverage of all leaves|"
                  + "Repeat after 14-21 days if needed|"
                  + "Alert neighbouring farmers immediately",

                    "Plant rust-resistant varieties "
                  + "(AARI-2011, Punjab-2011)|"
                  + "Sow at recommended time — avoid late sowing|"
                  + "Apply preventive fungicide at tillering|"
                  + "Monitor crop weekly from tillering to fill|"
                  + "Avoid excess nitrogen fertilizer",

                    "Rapid",
                    "10-70% yield loss depending on timing",
                    "Temps 15-22°C, dew 6+ hours, "
                  + "humidity above 85%, overcast",
                    "Contact agriculture department if more than "
                  + "5% of leaves show pustules before heading"
                ),

                ["wheat_yellow_rust"] = (
                    "Wheat Yellow Rust (Stripe Rust) caused by "
                  + "Puccinia striiformis is characterised by "
                  + "yellow stripes along leaf veins. It is "
                  + "favoured by cool temperatures and can "
                  + "spread explosively in the right conditions.",

                    "Yellow-orange pustules in stripes along veins|"
                  + "Dusty yellow powder rubs off on touch|"
                  + "Stripes run parallel to leaf length|"
                  + "Severe cases cause complete leaf yellowing|"
                  + "Infected spikes show poor grain fill",

                    "Apply Propiconazole 25% EC at 0.5ml/L|"
                  + "Apply Tebuconazole for severe infections|"
                  + "Spray immediately at first sign|"
                  + "Cover all leaf surfaces thoroughly|"
                  + "Repeat in 14-21 days if needed",

                    "Plant stripe rust-resistant varieties|"
                  + "Monitor crops in cool wet seasons closely|"
                  + "Apply preventive fungicide at tillering|"
                  + "Avoid late sowing which increases exposure|"
                  + "Alert local agriculture extension office",

                    "Rapid",
                    "20-80% yield loss in severe epidemics",
                    "Cool temps 10-15°C, "
                  + "humidity above 80%, morning dew",
                    "Contact department immediately — "
                  + "stripe rust spreads extremely rapidly "
                  + "in cool conditions"
                ),

                ["wheat_healthy"] = (
                    "Your wheat crop shows no signs of disease. "
                  + "Maintain your current management practices.",

                    "Uniform green healthy leaves|"
                  + "No rust pustules or stripe patterns|"
                  + "Normal growth and tillering|"
                  + "Healthy root and stem development",

                    "No treatment required|"
                  + "Continue regular fertilization schedule|"
                  + "Monitor weekly for early disease signs|"
                  + "Ensure adequate irrigation at key stages",

                    "Continue weekly field monitoring|"
                  + "Maintain balanced nitrogen fertilization|"
                  + "Keep good records of field conditions|"
                  + "Plan resistant variety for next season",

                    "N/A",
                    "No impact — crop is healthy",
                    "Not applicable",
                    "Consult for routine fertilization advice"
                ),

                ["potato_early_blight"] = (
                    "Potato Early Blight caused by Alternaria "
                  + "solani appears on older lower leaves first "
                  + "with distinctive concentric ring patterns. "
                  + "It reduces photosynthesis and can affect "
                  + "tuber quality.",

                    "Dark brown spots with concentric rings|"
                  + "Yellow halo around lesions|"
                  + "Lower leaves affected first|"
                  + "Lesions merge into large dead patches|"
                  + "Sunken dark spots on tubers",

                    "Remove infected lower leaves|"
                  + "Apply Chlorothalonil or Mancozeb spray|"
                  + "Spray every 7-10 days|"
                  + "Mulch to reduce soil splash|"
                  + "Avoid overhead irrigation",

                    "Use certified seed potatoes|"
                  + "Practice crop rotation 2+ years|"
                  + "Apply thick mulch around plants|"
                  + "Maintain proper plant spacing",

                    "Moderate",
                    "20-30% yield loss",
                    "Alternating wet and dry periods, "
                  + "temps 24-29°C",
                    "Consult if more than 40% of foliage affected"
                ),

                ["potato_late_blight"] = (
                    "Potato Late Blight caused by Phytophthora "
                  + "infestans is the most destructive potato "
                  + "disease in history. It can destroy an "
                  + "entire field in 7-10 days. Immediate "
                  + "action is absolutely critical.",

                    "Dark water-soaked greasy leaf lesions|"
                  + "White fluffy growth on leaf undersides|"
                  + "Entire leaf dies within 48-72 hours|"
                  + "Brown-black stem collapse lesions|"
                  + "Reddish-brown rot on tubers",

                    "ACT IMMEDIATELY — critical priority|"
                  + "Apply Ridomil Gold (Metalaxyl + Mancozeb) "
                  + "at 2.5g/L|"
                  + "Spray every 5-7 days in wet weather|"
                  + "Destroy heavily infected plants|"
                  + "Do not harvest in wet conditions",

                    "Use certified blight-free seed potatoes|"
                  + "Plant resistant varieties (Desiree, Diamant)|"
                  + "Apply Mancozeb preventively in wet seasons|"
                  + "Ensure good field drainage always|"
                  + "Monitor weather and spray before rain",

                    "Rapid",
                    "50-100% total crop loss possible",
                    "Cool temps 10-20°C, humidity above 90%, "
                  + "frequent rain or heavy dew",
                    "Contact agronomist IMMEDIATELY — "
                  + "this is a crop emergency"
                ),

                ["potato_healthy"] = (
                    "Your potato crop is healthy with no "
                  + "visible signs of disease or stress.",

                    "Uniform green foliage|"
                  + "No lesions or discoloration|"
                  + "Normal healthy growth|"
                  + "Good root and tuber development",

                    "No treatment required|"
                  + "Continue regular irrigation|"
                  + "Monitor weekly for disease signs|"
                  + "Maintain fertilization schedule",

                    "Monitor for late blight in wet cool weather|"
                  + "Apply preventive Mancozeb spray if needed|"
                  + "Maintain good field drainage|"
                  + "Keep records for variety planning",

                    "N/A",
                    "No impact — crop is healthy",
                    "Not applicable",
                    "Consult for routine crop management advice"
                ),

                ["corn_common_rust"] = (
                    "Corn Common Rust caused by Puccinia sorghi "
                  + "reduces photosynthetic capacity and grain "
                  + "fill. Most damaging when infection occurs "
                  + "before silking. Spores travel long distances "
                  + "by wind.",

                    "Brick-red oval pustules on both leaf sides|"
                  + "Scattered pattern across entire leaf|"
                  + "Powdery spores rub off when touched|"
                  + "Premature leaf yellowing in severe cases|"
                  + "Dark pustules appear later in season",

                    "Apply Propiconazole 25% EC at 0.5ml/L|"
                  + "Alternate with Azoxystrobin at 1ml/L|"
                  + "Most effective before tasselling stage|"
                  + "Repeat after 14 days if humid cool|"
                  + "Focus spray on upper canopy leaves",

                    "Plant rust-resistant hybrid maize varieties|"
                  + "Avoid late planting into cool wet periods|"
                  + "Ensure adequate potassium fertilization|"
                  + "Monitor from V6 growth stage onward|"
                  + "Early planting avoids worst rust periods",

                    "Moderate",
                    "10-25% yield loss before tasselling",
                    "Cool temps 16-23°C, heavy dew, "
                  + "humidity above 80%",
                    "Consult if more than 50% of leaf area "
                  + "shows pustules before tasselling"
                ),

                ["corn_northern_blight"] = (
                    "Corn Northern Blight caused by "
                  + "Exserohilum turcicum produces long "
                  + "cigar-shaped lesions. Severe infection "
                  + "before tasselling causes significant "
                  + "yield loss by reducing photosynthesis.",

                    "Long cigar-shaped grey-green lesions|"
                  + "Lesions 2-15cm long, tan in centre|"
                  + "Dark sporulation visible on lesion surface|"
                  + "Lesions coalesce in severe infections|"
                  + "Complete leaf blight in epidemic conditions",

                    "Apply Azoxystrobin + Propiconazole mixture|"
                  + "Spray at first sign of lesions|"
                  + "Repeat every 14 days while conditions persist|"
                  + "Ensure full leaf coverage|"
                  + "Monitor after each rain event",

                    "Plant resistant hybrid varieties|"
                  + "Practice crop rotation with soybeans or wheat|"
                  + "Remove and destroy infected debris|"
                  + "Avoid excessive nitrogen that increases risk|"
                  + "Monitor from V6 growth stage",

                    "Moderate",
                    "15-30% yield loss in susceptible varieties",
                    "Moderate temps 18-27°C, "
                  + "humidity above 80%, overcast",
                    "Consult if lesions appear on ear leaves "
                  + "before silking"
                ),

                ["corn_healthy"] = (
                    "Your maize crop is healthy with no "
                  + "visible signs of disease or stress.",

                    "Uniform deep green healthy leaves|"
                  + "No lesions, pustules or discoloration|"
                  + "Normal vigorous growth and development|"
                  + "Good tasselling and ear formation",

                    "No treatment required at this time|"
                  + "Continue regular fertilization|"
                  + "Monitor weekly for disease signs|"
                  + "Ensure adequate irrigation at key stages",

                    "Continue weekly crop monitoring|"
                  + "Maintain balanced NPK fertilization|"
                  + "Keep good field records|"
                  + "Plan resistant variety for next season",

                    "N/A",
                    "No impact — crop is healthy",
                    "Not applicable",
                    "Consult for routine seasonal advice"
                ),

                ["corn_cercospora_leaf_spot"] = (
                    "Cercospora Leaf Spot caused by "
                  + "Cercospora zeae-maydis produces grey "
                  + "rectangular spots bounded by leaf veins. "
                  + "It is most damaging in areas with "
                  + "prolonged leaf wetness.",

                    "Grey to tan rectangular leaf spots|"
                  + "Spots bounded and limited by leaf veins|"
                  + "Pale green halo surrounds lesions|"
                  + "Lesions merge in severe infections|"
                  + "Brown papery appearance on affected areas",

                    "Apply Azoxystrobin fungicide at label rate|"
                  + "Alternate with Propiconazole for resistance|"
                  + "Spray at first lesion detection|"
                  + "Ensure complete leaf coverage|"
                  + "Repeat every 14 days in humid conditions",

                    "Plant highly resistant hybrid varieties|"
                  + "Practice crop rotation|"
                  + "Remove and destroy crop debris|"
                  + "Avoid excessive nitrogen fertilizer|"
                  + "Improve air circulation through plant spacing",

                    "Moderate",
                    "10-20% yield loss in susceptible hybrids",
                    "Temps 20-30°C, "
                  + "humidity above 80%, prolonged leaf wetness",
                    "Consult if more than 25% of leaf area "
                  + "shows lesions before grain fill"
                ),

                ["rice_healthy"] = (
                    "Your rice crop is healthy with no "
                  + "visible signs of disease or pest damage.",

                    "Uniform green healthy tillers|"
                  + "No lesions, spots or discoloration|"
                  + "Normal growth and tillering|"
                  + "Good root development",

                    "No treatment required|"
                  + "Continue irrigation schedule|"
                  + "Monitor weekly for disease signs|"
                  + "Maintain fertilization plan",

                    "Monitor for blast in humid conditions|"
                  + "Apply preventive fungicide if blast "
                  + "is common in your area|"
                  + "Maintain proper water management|"
                  + "Use balanced nitrogen fertilization",

                    "N/A",
                    "No impact — crop is healthy",
                    "Not applicable",
                    "Consult for routine crop management advice"
                ),

                ["pepper_bacterial_spot"] = (
                    "Pepper Bacterial Spot caused by "
                  + "Xanthomonas euvesicatoria is similar "
                  + "to tomato bacterial spot. It affects "
                  + "leaves, stems, and fruit causing "
                  + "significant quality losses.",

                    "Small water-soaked spots on leaves|"
                  + "Spots turn dark with yellow halo|"
                  + "Raised scab-like spots on fruit|"
                  + "Leaf drop in severe infections|"
                  + "Dark stem streaks",

                    "Apply copper hydroxide at 1.5g/L|"
                  + "Combine with Mancozeb for efficacy|"
                  + "Spray every 5-7 days in wet weather|"
                  + "Remove infected plant material|"
                  + "Avoid working in wet field conditions",

                    "Use certified disease-free seeds|"
                  + "Rotate with non-solanaceous crops|"
                  + "Use drip irrigation only|"
                  + "Disinfect tools between plants|"
                  + "Plant resistant varieties",

                    "Moderate",
                    "20-40% marketable yield loss",
                    "Warm temps 25-30°C, "
                  + "frequent rain, high humidity",
                    "Consult if more than 15% of plants "
                  + "show fruit infection"
                ),

                ["pepper_healthy"] = (
                    "Your pepper crop is healthy with no "
                  + "visible signs of disease.",

                    "Uniform healthy green foliage|"
                  + "No spots, lesions or discoloration|"
                  + "Normal vigorous growth|"
                  + "Good fruit set and development",

                    "No treatment required|"
                  + "Continue regular crop management|"
                  + "Monitor weekly for disease signs|"
                  + "Maintain fertilization schedule",

                    "Monitor for bacterial spot in wet seasons|"
                  + "Use drip irrigation to protect foliage|"
                  + "Maintain good plant spacing|"
                  + "Remove crop debris after harvest",

                    "N/A",
                    "No impact — crop is healthy",
                    "Not applicable",
                    "Consult for routine management advice"
                ),
            };

            // Update each disease record
            foreach (var (label, info) in details)
            {
                var disease = await context.Diseases
                    .FirstOrDefaultAsync(d =>
                        d.ModelLabel == label);

                if (disease is null) continue;

                // Only update if detailed description is empty
                if (!string.IsNullOrWhiteSpace(
                        disease.DetailedDescription))
                    continue;

                disease.DetailedDescription = info.Detailed;
                disease.VisualSymptoms = info.Symptoms;
                disease.TreatmentSteps = info.Treatments;
                disease.PreventionMethods = info.Prevention;
                disease.SpreadRate = info.Spread;
                disease.EconomicImpact = info.Impact;
                disease.FavorableConditions = info.Conditions;
                disease.WhenToConsultExpert = info.Expert;
                disease.UpdatedAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync();
            Console.WriteLine(
                "✅ Detailed disease info seeded successfully.");
        }
    }

}