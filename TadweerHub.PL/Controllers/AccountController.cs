using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.PL.Mock;
using TadweerHub.PL.ViewModels.Account;

namespace TadweerHub.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> userManager;
        private readonly SignInManager<User> signInManager;
        private readonly RoleManager<IdentityRole<int>> roleManager;
        private readonly IAccountService accountService;
        private readonly IWebHostEnvironment env;

        public AccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole<int>> roleManager,
            IAccountService accountService,
            IWebHostEnvironment env)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
            this.roleManager = roleManager;
            this.accountService = accountService;
            this.env = env;
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
                return View(model);
            }
            if (user.Status == UserStatus.Pending)
            {
                ModelState.AddModelError(string.Empty, "حسابك قيد المراجعة من الإدارة، سيتم تفعيله خلال 6 ساعات من التسجيل بحد أقصي.");
                return View(model);
            }
            if (user.Status == UserStatus.Rejected)
            {
                ModelState.AddModelError(string.Empty, "عذراً، تم رفض طلب تفعيل حسابك من الإدارة.");
                return View(model);
            }

            var result = await signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false
                );

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
                return View(model);
            }

            var (homeController, homeAction) =
            User.IsInRole("Workshop") ? ("Lots", "Index") :
            User.IsInRole("Factory") ? ("Factory", "Dashboard") :
            User.IsInRole("Driver") ? ("Driver", "Index") :
            User.IsInRole("Admin") ? ("Admin", "Dashboard") :
                                    ("Home", "Index");
            return RedirectToAction(homeAction, homeController);
        }

        [HttpGet]
        public IActionResult Register(string? role)
        {
            var selectedRole = role is "factory" or "workshop" or "driver" ? role : "workshop";
            return View(new RegisterVM { Role = selectedRole });
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterVM model)
        {
            if (!ModelState.IsValid) return View(model);

            if (accountService.IsEmailTaken(model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "البريد الإلكتروني مسجل بالفعل.");
                return View(model);
            }

            if (accountService.IsPhoneTaken(model.Phone))
            {
                ModelState.AddModelError(nameof(model.Phone), "رقم الهاتف مسجل بالفعل.");
                return View(model);
            }

            if (model.Role == "driver" && !string.IsNullOrWhiteSpace(model.PlateNumber)
            && accountService.IsPlateNumberTaken(model.PlateNumber))
            {
                ModelState.AddModelError(nameof(model.PlateNumber), "رقم اللوحة المعدنية مسجل بالفعل.");
                return View(model);
            }

            UserRole roleEnum;
            if (model.Role == "factory") roleEnum = UserRole.Factory;
            else if (model.Role == "driver") roleEnum = UserRole.Driver;
            else roleEnum = UserRole.Workshop;

            var user = new User
            {
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.Phone,
                FullName = model.FullName,
                Role = roleEnum,
                Status = UserStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            var roleName = roleEnum.ToString();
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole<int>(roleName));

            await userManager.AddToRoleAsync(user, roleName);

            var docs = new List<RegistrationDocument>();
            var doc1Url = await SaveFileAsync(model.Doc1);
            if (doc1Url != null)
            {
                var doc1Type = roleEnum == UserRole.Factory ? "سجل تجاري"
                             : roleEnum == UserRole.Driver ? "رخصة قيادة"
                             : "بطاقة رقم قومي";
                docs.Add(new RegistrationDocument
                {
                    DocType = doc1Type,
                    FileUrl = doc1Url
                });
            }

            var doc2Url = await SaveFileAsync(model.Doc2);
            if (doc2Url != null && roleEnum != UserRole.Workshop)
            {
                var doc2Type = roleEnum == UserRole.Factory ? "بطاقة ضريبية" : "رخصة مركبة";
                docs.Add(new RegistrationDocument
                {
                    DocType = doc2Type,
                    FileUrl = doc2Url
                });
            }

            // استكمال البروفايل والمحفظة وطلب التوثيق في الـ BLL
            accountService.CompleteRegistration(
                user.Id, roleEnum, model.Governorate,
                model.EntityName, model.Address,
                model.VehicleType, model.PlateNumber, docs);

            TempData["Success"] = "تم إرسال طلب التسجيل بنجاح! سيتم مراجعة بياناتك وتفعيل حسابك خلال 6 ساعات.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        private async Task<string?> SaveFileAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return null;

            var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsFolder = Path.Combine(webRoot, "uploads", "docs");
            Directory.CreateDirectory(uploadsFolder);

            var extension = Path.GetExtension(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/docs/{uniqueFileName}";
        }
    }
}
