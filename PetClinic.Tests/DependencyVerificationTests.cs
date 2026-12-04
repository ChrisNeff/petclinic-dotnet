using NSubstitute;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;
using Shouldly;

namespace PetClinic.Tests;

public class DependencyVerificationTests
{
    [Fact]
    public async Task XUnit_NSubstitute_and_Shouldly_work_together()
    {
        var owner = new Owner { FirstName = "Betty", LastName = "Davis" };
        var repository = Substitute.For<IOwnerRepository>();
        repository.GetByIdAsync(1).Returns(owner);

        var result = await repository.GetByIdAsync(1);

        result.ShouldNotBeNull();
        result.FullName.ShouldBe("Betty Davis");
        await repository.Received(1).GetByIdAsync(1);
    }
}
