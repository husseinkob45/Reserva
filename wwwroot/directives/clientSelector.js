(function () {
    "use strict";

    angular.module("adminApp")
        .directive("clientSelector", ClientSelector);

    ClientSelector.$inject = ["$http"];
    function ClientSelector($http) {
        return {
            restrict: "E",
            scope: {
                selectedId: "=",
                onChange: "&",
                placeholder: "@"
            },
            templateUrl: "clientSelectorTemplate.html",
            link: function (scope) {

                $http.get("/api/clientsapi/GetAllClients")
                    .then(function (res) {
                        scope.clients = res.data;
                    })
                    .catch(function (err) {
                        console.error("clientSelector: load failed", err);
                    });

                scope.changed = function () {
                    if (scope.onChange) {
                        scope.onChange({ clientId: scope.selectedId });
                    }
                };

                scope.getData = function () {
                    return scope.selectedId;
                };
            }
        };
    }
})();