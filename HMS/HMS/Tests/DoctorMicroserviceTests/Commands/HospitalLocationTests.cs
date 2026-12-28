using System.Text.Json;
using Common.Enums;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;

namespace DoctorMicroserviceTests.Commands
{
    public class HospitalLocationTests
    {
        private static Doctor LocatedDoctor()
        {
            var doctor = new Doctor("Dr. Rao", Specialization.Cardiology, "PMC-1", "987-654-3210", "City Care");
            doctor.SetHospitalLocation(30.7333, 76.7794, "Chandigarh", "160017");
            return doctor;
        }

        [Fact]
        public void Location_survives_the_json_cache()
        {
            var cached = JsonSerializer.Deserialize<Doctor>(JsonSerializer.Serialize(LocatedDoctor()))!;

            Assert.Equal(30.7333, cached.HospitalLatitude);
            Assert.Equal(76.7794, cached.HospitalLongitude);
            Assert.Equal("Chandigarh", cached.HospitalCity);
            Assert.Equal("160017", cached.HospitalPinCode);
        }

        [Theory]
        [InlineData("City Care", true)]
        [InlineData("Lake Hospital", false)]
        public void Location_is_kept_only_while_the_hospital_is_the_same(string hospital, bool kept)
        {
            var doctor = LocatedDoctor();

            doctor.Update("Dr. Rao", Specialization.Cardiology, "PMC-1", "987-654-3210", hospital);

            Assert.Equal(kept, doctor.HospitalLatitude.HasValue);
        }

        [Theory]
        [InlineData("160017", true)]
        [InlineData("", true)]
        [InlineData("16001", false)]
        [InlineData("16001A", false)]
        public void Pin_code_is_optional_but_six_digits(string pinCode, bool valid)
        {
            var command = new SetHospitalLocationCommand { PinCode = pinCode };

            Assert.Equal(valid, new SetHospitalLocationCommandValidator().Validate(command).IsValid);
        }

        [Theory]
        [InlineData(30.7, 76.7, true)]
        [InlineData(null, null, true)]
        [InlineData(30.7, null, false)]
        [InlineData(null, 76.7, false)]
        [InlineData(91.0, 76.7, false)]
        [InlineData(30.7, 181.0, false)]
        public void Coordinates_must_be_a_pair_in_range(double? latitude, double? longitude, bool valid)
        {
            var command = new SetHospitalLocationCommand { Latitude = latitude, Longitude = longitude };

            Assert.Equal(valid, new SetHospitalLocationCommandValidator().Validate(command).IsValid);
        }
    }
}
