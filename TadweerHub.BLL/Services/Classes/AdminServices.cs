using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class AdminServices : IAdminServices
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IRegistrationRequestRepository _registrationRequestRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFactoryRepository _factoryRepository;
        private readonly IWorkshopRepository _workshopRepository;
        private readonly IDriverRepository _driverRepository;
        private readonly INotificationService _notificationService;
        public AdminServices(
            IOrderRepository orderRepo,
            IRegistrationRequestRepository registrationRequestRepo,
            IUserRepository userRepository,
            IFactoryRepository factoryRepo,
            IWorkshopRepository workshopRepo,
            IDriverRepository driverRepo,
            INotificationService notificationService
            )
        {
            _orderRepository = orderRepo;
            _registrationRequestRepository = registrationRequestRepo;
            _userRepository = userRepository;
            _factoryRepository = factoryRepo;
            _workshopRepository = workshopRepo;
            _driverRepository = driverRepo;
            _notificationService = notificationService;
        }
        public void ApproveAccount(int requestId)
        {
            var request = _registrationRequestRepository.GetById(requestId);
            if (request == null) return;

            request.Status = RegistrationStatus.Approved;
            request.ReviewedAt = DateTime.UtcNow;
            _registrationRequestRepository.Update(request);

            var user = _userRepository.GetById(request.UserId);
            if (user != null)
            {
                user.Status = UserStatus.Active;
                _userRepository.Update(user);
                _notificationService.Send(user.Id, "تم تفعيل حسابك", "تمت مراجعة مستنداتك والموافقة على تفعيل حسابك في تدوير هب.", "account");
            }

            _registrationRequestRepository.Save();
        }

        public List<Order> GetDashboardOrders()
        {
            return _orderRepository.GetAllWithDetails();
        }

        public List<RegistrationRequest> GetPendingAccounts()
        {
            return _registrationRequestRepository.GetPending()
                .ToList();
        }

        public string GetUserGovernorate(User user)
        {
            if (user.Role == UserRole.Factory)
                return _factoryRepository.GetByUserId(user.Id)?.Governorate ?? "_";
            else if (user.Role == UserRole.Workshop)
                return _workshopRepository.GetByUserId(user.Id)?.Governorate ?? "_";
            else if (user.Role == UserRole.Driver)
                return _driverRepository.GetByUserId(user.Id)?.Governorate ?? "_";
            else
                return "_";
        }

        public void RejectAccount(int requestId)
        {
            var request = _registrationRequestRepository.GetById(requestId);
            if (request == null) return;

            request.Status = RegistrationStatus.Rejected;
            request.ReviewedAt = DateTime.UtcNow;
            _registrationRequestRepository.Update(request);

            var user = _userRepository.GetById(request.UserId);
            if (user != null)
            {
                user.Status = UserStatus.Rejected;
                _userRepository.Update(user);
                _notificationService.Send(user.Id, "تم رفض طلب التفعيل", "يرجى مراجعة المستندات المرفوعة والتواصل مع الإدارة.", "account");
            }

            _registrationRequestRepository.Save();
        }
    }
}
