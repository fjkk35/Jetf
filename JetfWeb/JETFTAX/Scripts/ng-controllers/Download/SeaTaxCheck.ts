interface SeaTaxCheckResultRow {
    workArea: string;
    executedAt: string | null;
}

interface SeaTaxCheckResponse {
    rows?: SeaTaxCheckResultRow[];
    message?: string;
}

interface SeaTaxCheckScope extends ng.IScope {
    form: { date: Date; datePopupOpened: boolean };
    dateOptions: { showWeeks: boolean };
    rows: SeaTaxCheckResultRow[];
    loading: boolean;
    search: () => void;
}

mainApp.controller('SeaTaxCheckController', ['$scope', '$http', '$filter', function (
    $scope: SeaTaxCheckScope,
    $http: ng.IHttpService,
    $filter: ng.IFilterService
) {
    $scope.form = { date: new Date(), datePopupOpened: false };
    $scope.dateOptions = { showWeeks: false };
    $scope.rows = [];
    $scope.loading = false;

    $scope.search = function () {
        if ($scope.loading) {
            return;
        }

        if (!$scope.form.date) {
            swal({ title: '請選擇日期', icon: 'error' });
            return;
        }

        $scope.rows = [];
        $scope.loading = true;
        var date = $filter('date')($scope.form.date, 'yyyy-MM-dd');

        $http.post<SeaTaxCheckResponse>(Router.action('SeaTaxCheck', 'Search'), { date: date }).then(function (response) {
            if (!response.data || !response.data.rows) {
                swal({ title: (response.data && response.data.message) || '查詢失敗', icon: 'error' });
                return;
            }

            $scope.rows = response.data.rows;
        }).catch(function () {
            swal({ title: '查詢失敗', text: '請稍後再試', icon: 'error' });
        }).finally(function () {
            $scope.loading = false;
        });
    };
}]);
