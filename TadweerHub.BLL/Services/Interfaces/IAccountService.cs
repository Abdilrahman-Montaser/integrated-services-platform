using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IAccountService
    {
        bool IsEmailTaken(string email);
        bool IsPhoneTaken(string phone);
        bool IsPlateNumberTaken(string plateNumber);
        void CompleteRegistration(
            int userId,
            UserRole role,
            string governorate,
            string? entityName,
            string? address,
            string? vehicleType,
            string? plateNumber,
            List<RegistrationDocument> documents);
    }
}
