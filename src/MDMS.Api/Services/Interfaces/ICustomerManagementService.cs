using MDMS.Api.DTOs.Customers;

namespace MDMS.Api.Services.Interfaces;

public interface ICustomerManagementService
{
    Task<CustomerWriteResult> CreateAsync(
        CustomerDetailsRequest request,
        CancellationToken ct = default);

    Task<CustomerWriteResult> UpdateAsync(
        string customerId,
        CustomerDetailsRequest request,
        CancellationToken ct = default);

    Task<CustomerWriteResult> SetStatusAsync(
        string customerId,
        CustomerStatusRequest request,
        CancellationToken ct = default);
}