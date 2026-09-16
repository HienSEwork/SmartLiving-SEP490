package com.smartliving.modules.auth.api.http.controller;

import com.smartliving.common.response.ApiResponse;
import com.smartliving.modules.auth.api.http.request.LoginRequest;
import com.smartliving.modules.auth.api.http.response.LoginResponse;
import com.smartliving.modules.auth.application.service.AuthService;
import jakarta.validation.Valid;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/auth")
public class AuthController {
    private final AuthService authService;

    public AuthController(AuthService authService) {
        this.authService = authService;
    }

    @PostMapping("/login")
    public ApiResponse<LoginResponse> login(@Valid @RequestBody LoginRequest request) {
        return ApiResponse.ok(authService.login(request));
    }
}
