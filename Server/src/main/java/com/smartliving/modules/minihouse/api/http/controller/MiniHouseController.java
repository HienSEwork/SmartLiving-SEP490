package com.smartliving.modules.minihouse.api.http.controller;

import com.smartliving.common.response.ApiResponse;
import com.smartliving.modules.minihouse.api.http.response.MiniHouseResponse;
import com.smartliving.modules.minihouse.application.service.MiniHouseService;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

@RestController
@RequestMapping("/api/v1/minihouses")
public class MiniHouseController {
    private final MiniHouseService miniHouseService;

    public MiniHouseController(MiniHouseService miniHouseService) {
        this.miniHouseService = miniHouseService;
    }

    @GetMapping
    public ApiResponse<List<MiniHouseResponse>> findAll() {
        return ApiResponse.ok(miniHouseService.findAll());
    }
}
