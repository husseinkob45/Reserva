(function () {
    "use strict";

    angular.module("adminApp")
        .directive("phoneNumberSelector", PhoneNumberSelector);

    PhoneNumberSelector.$inject = ["$http"];
    function PhoneNumberSelector($http) {
        return {
            restrict: "E",
            scope: {
                selectedId: "=",
                onChange: "&",
                placeholder: "@"
            },
            templateUrl: "phoneNumberSelectorTemplate.html",
            link: function (scope) {

                $http.get("/api/phonenumbersapi/GetAllPhoneNumbers")
                    .then(function (res) {
                        scope.phoneNumbers = res.data;
                    })
                    .catch(function (err) {
                        console.error("phoneNumberSelector: load failed", err);
                    });

                scope.changed = function () {
                    if (scope.onChange) {
                        scope.onChange({ phoneNumberId: scope.selectedId });
                    }
                };

                scope.getData = function () {
                    return scope.selectedId;
                };
            }
        };
    }
})();