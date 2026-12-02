using MDMS.Api.Common.Exceptions;

namespace MDMS.Api.DTOs.Common;

public sealed record PageRequest(
    int Page = 1,
    int PageSize = 10)
{
    public int Offset
    {
        get
        {
            return checked((Page - 1) * PageSize);
        }
    }

    public void Validate()
    {
        if (Page < 1)
        {
            throw new RequestValidationException(
                "Page must be greater than or equal to 1.");
        }

        if (PageSize < 1 || PageSize > 100)
        {
            throw new RequestValidationException(
                "Page size must be between 1 and 100.");
        }

        if ((long)(Page - 1) * PageSize > int.MaxValue)
        {
            throw new RequestValidationException(
                "Requested page is too large.");
        }
    }
}