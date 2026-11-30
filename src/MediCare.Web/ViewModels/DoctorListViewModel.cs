using MediCare.Services.Contracts.Common;
using MediCare.Services.Contracts.Dtos;

namespace MediCare.Web.ViewModels;

public record DoctorListViewModel(DoctorFilter Filter, PagedResult<DoctorCardDto> Doctors, IReadOnlyList<SpecializationDto> Specializations);
