using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class AccountService : IAccountService
    {
        private readonly IUserRepository userRepo;
        private readonly IFactoryRepository factoryRepo;
        private readonly IWorkshopRepository workshopRepo;
        private readonly IDriverRepository driverRepo;
        private readonly IWalletRepository walletRepo;
        private readonly IRegistrationRequestRepository requestRepo;
        private readonly IRegistrationDocumentRepository docRepo;

        public AccountService(
            IUserRepository userRepo,
            IFactoryRepository factoryRepo,
            IWorkshopRepository workshopRepo,
            IDriverRepository driverRepo,
            IWalletRepository walletRepo,
            IRegistrationRequestRepository requestRepo,
            IRegistrationDocumentRepository docRepo)
        {
            this.userRepo = userRepo;
            this.factoryRepo = factoryRepo;
            this.workshopRepo = workshopRepo;
            this.driverRepo = driverRepo;
            this.walletRepo = walletRepo;
            this.requestRepo = requestRepo;
            this.docRepo = docRepo;
        }

        public void CompleteRegistration(
            int userId, 
            UserRole role, 
            string governorate, 
            string? entityName, 
            string? address, 
            string? vehicleType, 
            string? plateNumber, 
            List<RegistrationDocument> documents
            )
        {
            if (role == UserRole.Factory)
            {
                factoryRepo.Add(new Factory
                {
                    UserId = userId,
                    CompanyName = entityName ?? "",
                    Governorate = governorate,
                    Address = address ?? ""
                });
            } else if (role == UserRole.Workshop)
            {
                workshopRepo.Add(new Workshop
                {
                    UserId = userId,
                    WorkshopName = entityName ?? "",
                    Governorate = governorate,
                    Address = address ?? ""
                });
            } else if (role == UserRole.Driver)
            {
                driverRepo.Add(new Driver
                {
                    UserId = userId,
                    Governorate = governorate,
                    VehicleType = vehicleType ?? "",
                    PlateNumber = plateNumber ?? "",
                    IsAvailable = true
                });
            }

            walletRepo.Add(new Wallet
            {
                UserId = userId,
                AvailableBalance = 0m,
                HeldBalance = 0m
            });

            var request = new RegistrationRequest
            {
                UserId = userId,
                RequestNo = $"REQ-{DateTime.UtcNow:yyyyMMdd}-{userId}",
                Status = RegistrationStatus.Pending,
                SubmittedAt = DateTime.UtcNow
            };

            requestRepo.Add(request);
            requestRepo.Save();

            foreach (var doc in documents)
            {
                doc.RequestId = request.RequestId;
                doc.UploadedAt = DateTime.UtcNow;
                docRepo.Add(doc);
            }
            docRepo.Save();
        }

        public bool IsEmailTaken(string email)
        {
            return userRepo.EmailExists(email);
        }

        public bool IsPhoneTaken(string phone)
        {
            return userRepo.PhoneExists(phone);
        }

        public bool IsPlateNumberTaken(string plateNumber)
        {
            return driverRepo.PlateNumberExists(plateNumber);
        }
    }
}
