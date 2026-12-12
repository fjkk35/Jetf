interface SeaShenzhenPalletDeliveryShipmentRow {
    Id: number;
    TrackingNo: string;
    BlNo: string;
    OrderNo: string;
    JetfSerial: string;
    TransTimeText: string;
    TransName: string;
    Importer: string;
    ImporterAddress: string;
    ImporterPhone: string;
    ItemName: string;
    Cc: number | null;
    Quantity: number | null;
    Volume: number | null;
    Gw: number;
    Memo: string;
    Claimant: string;
    TaxPayment: string;
    PalletFee: number;
}

interface SeaShenzhenPalletDeliveryShipmentResponse {
    Data?: SeaShenzhenPalletDeliveryShipmentRow[];
    TotalCount?: number;
    error?: string;
}

interface SeaShenzhenPalletDeliveryExportResponse {
    fileGuid?: string;
    fileName?: string;
    msg?: string;
    Redirect?: boolean;
}

interface SeaShenzhenPalletDeliveryQueryScope extends ng.IScope {
    data: SeaShenzhenPalletDeliveryShipmentRow[];
    loading: boolean;
    exporting: boolean;
    isSearched: boolean;
    recordsInfo: string;
    currentPage: number;
    pageSize: string;
    totalCount: number;
    totalPages: number;
    searchForm: {
        jetfSerialList: string;
    };
    search: () => void;
    clearSearch: () => void;
    loadData: () => void;
    exportExcel: () => void;
    changePageSize: () => void;
    changePage: (page: number) => void;
    previousPage: () => void;
    nextPage: () => void;
    getPages: () => number[];
    parsePageSize: () => number;
}

mainApp.controller('SeaShenzhenPalletDeliveryQueryController', ['$scope', '$http', function (
    $scope: SeaShenzhenPalletDeliveryQueryScope,
    $http: ng.IHttpService
) {
    $scope.data = [];
    $scope.loading = false;
    $scope.exporting = false;
    $scope.isSearched = false;
    $scope.recordsInfo = '';
    $scope.currentPage = 1;
    $scope.pageSize = '10';
    $scope.totalCount = 0;
    $scope.totalPages = 0;
    $scope.searchForm = {
        jetfSerialList: ''
    };

    // 換頁與匯出都使用最近一次查詢的單號，避免查詢後修改輸入框造成結果不一致。
    var searchedJetfSerialList = '';

    $scope.search = function (): void {
        if (!hasJetfSerial()) {
            showError('請輸入託運單號');
            return;
        }

        searchedJetfSerialList = $scope.searchForm.jetfSerialList;
        $scope.currentPage = 1;
        $scope.loadData();
    };

    $scope.clearSearch = function (): void {
        $scope.searchForm = {
            jetfSerialList: ''
        };
        searchedJetfSerialList = '';
        $scope.data = [];
        $scope.isSearched = false;
        $scope.recordsInfo = '';
        $scope.currentPage = 1;
        $scope.totalCount = 0;
        $scope.totalPages = 0;
    };

    $scope.loadData = function (): void {
        $scope.loading = true;

        $http.post(Router.action('SeaShenzhenPalletDeliveryQuery', 'SearchData'), {
            JetfSerialList: searchedJetfSerialList,
            PageIndex: $scope.currentPage,
            PageSize: $scope.parsePageSize()
        })
            .then(function (response: ng.IHttpResponse<SeaShenzhenPalletDeliveryShipmentResponse>): void {
                var result = response.data || {};
                if (result.error) {
                    showError('查詢失敗: ' + result.error);
                    return;
                }

                $scope.data = result.Data || [];
                $scope.totalCount = result.TotalCount || 0;
                $scope.totalPages = Math.ceil($scope.totalCount / $scope.parsePageSize()) || 0;
                $scope.isSearched = true;
                updateRecordsInfo();
            })
            .catch(function (): void {
                showError('查詢失敗，請稍後再試');
            })
            .finally(function (): void {
                $scope.loading = false;
            });
    };

    $scope.exportExcel = function (): void {
        if (!hasJetfSerial()) {
            showError('請輸入託運單號');
            return;
        }

        $scope.exporting = true;

        $http.post(Router.action('SeaShenzhenPalletDeliveryQuery', 'ExportExcel'), {
            JetfSerialList: $scope.searchForm.jetfSerialList
        })
            .then(function (response: ng.IHttpResponse<SeaShenzhenPalletDeliveryExportResponse>): void {
                var data = response.data || {};

                if (data.Redirect) {
                    window.location.href = Router.action('Account', 'Login');
                    return;
                }

                if (data.msg) {
                    showError(data.msg);
                    return;
                }

                if (data.fileGuid && data.fileName) {
                    var downloadUrl = Router.action('Download', 'DownloadFile') + '?fileGuid=' + data.fileGuid + '&fileName=' + encodeURIComponent(data.fileName);
                    var link = document.createElement('a');
                    link.href = downloadUrl;
                    link.download = data.fileName;
                    document.body.appendChild(link);
                    link.click();
                    document.body.removeChild(link);
                }
            })
            .catch(function (): void {
                showError('下載發生錯誤，請稍後再試');
            })
            .finally(function (): void {
                $scope.exporting = false;
            });
    };

    $scope.changePageSize = function (): void {
        $scope.currentPage = 1;
        $scope.loadData();
    };

    $scope.changePage = function (page: number): void {
        if (page < 1 || page > $scope.totalPages || page === $scope.currentPage) {
            return;
        }

        $scope.currentPage = page;
        $scope.loadData();
    };

    $scope.previousPage = function (): void {
        if ($scope.currentPage > 1) {
            $scope.currentPage--;
            $scope.loadData();
        }
    };

    $scope.nextPage = function (): void {
        if ($scope.currentPage < $scope.totalPages) {
            $scope.currentPage++;
            $scope.loadData();
        }
    };

    $scope.getPages = function (): number[] {
        var pages: number[] = [];
        var startPage = Math.max(1, $scope.currentPage - 2);
        var endPage = Math.min($scope.totalPages, $scope.currentPage + 2);

        for (var i = startPage; i <= endPage; i++) {
            pages.push(i);
        }

        return pages;
    };

    $scope.parsePageSize = function (): number {
        return parseInt($scope.pageSize, 10);
    };

    function hasJetfSerial(): boolean {
        return !!($scope.searchForm.jetfSerialList && $scope.searchForm.jetfSerialList.trim());
    }

    function updateRecordsInfo(): void {
        if ($scope.totalCount === 0) {
            $scope.recordsInfo = '共 0 筆';
            return;
        }

        var pageSize = $scope.parsePageSize();
        var start = ($scope.currentPage - 1) * pageSize + 1;
        var end = Math.min($scope.currentPage * pageSize, $scope.totalCount);
        $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + $scope.totalCount + ' 筆';
    }

    function showError(message: string): void {
        swal({
            title: '錯誤',
            text: message,
            icon: 'error'
        });
    }
}]);
